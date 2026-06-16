using System.Net.WebSockets;
using System.Text;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class HandshakeIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public HandshakeIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
            });
        }

        [Fact]
        public async Task Client_Can_Connect_And_Receive_HelloClient()
        {
            // Arrange
            var client = _factory.Server.CreateWebSocketClient();
            var uri = new Uri(_factory.Server.BaseAddress, "/");

            using var webSocket = await client.ConnectAsync(uri, CancellationToken.None);
            Assert.Equal(WebSocketState.Open, webSocket.State);

            // Act: Send HELLO_SERVER
            var helloServerMsg = new HelloServerData().UncheckedToMessage();
            var json = helloServerMsg.ToJson();
            var buffer = Encoding.UTF8.GetBytes(json);

            await webSocket.SendAsync(
                new ArraySegment<byte>(buffer),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );

            // Assert: Expect HELLO_CLIENT as response
            var receiveBuffer = new byte[1024 * 4];
            var result = await webSocket.ReceiveAsync(
                new ArraySegment<byte>(receiveBuffer),
                CancellationToken.None
            );

            var responseJson = Encoding.UTF8.GetString(receiveBuffer, 0, result.Count);

            // Check, wether the response is correct
            var (type, payload) = responseJson.UncheckedParseMessage();
            Assert.Equal(MessageType.HELLO_CLIENT, type);
            var helloData = Assert.IsType<HelloClientData>(payload);

            Assert.NotNull(helloData);
            Assert.NotNull(helloData.Sessions);
        }

        [Fact]
        public async Task Client_Can_Leave_And_Connect_To_Another_Session()
        {
            // Arrange
            var sessionManager = _factory.Services.GetRequiredService<SessionManager>();

            var sessionsField = typeof(SessionManager).GetField(
                "_sessions",
                BindingFlags.NonPublic | BindingFlags.Instance
            );
            var sessionsMap = (System.Collections.Concurrent.ConcurrentDictionary<Guid, Session>)sessionsField!.GetValue(sessionManager)!;

            // Get Session A (created automatically)
            var sessions = await sessionManager.GetAvailableSessionsAsync();
            var sessionAId = sessions[0].SessionId;
            var sessionA = sessionsMap[sessionAId];

            // Add dummy to Session A to prevent cleanup
            var dummyA = Helpers.CreateTestConnectedClient(sessionId: sessionAId, name: "DummyA");
            await sessionA.AddPlayerAsync(dummyA);

            // Create Session B using reflection
            var createSessionMethod = typeof(SessionManager).GetMethod(
                "CreateSessionAsync",
                BindingFlags.NonPublic | BindingFlags.Instance
            );
            var sessionB = await (Task<Session>)createSessionMethod!.Invoke(sessionManager, null)!;
            var sessionBId = sessionB.Id;

            // Add dummy to Session B to prevent cleanup
            var dummyB = Helpers.CreateTestConnectedClient(sessionId: sessionBId, name: "DummyB");
            await sessionB.AddPlayerAsync(dummyB);

            // Re-fetch sessions to verify both are preserved
            sessions = await sessionManager.GetAvailableSessionsAsync();
            Assert.True(sessions.Count >= 2);

            var client = _factory.Server.CreateWebSocketClient();
            var uri = new Uri(_factory.Server.BaseAddress, "/");

            using var webSocket = await client.ConnectAsync(uri, CancellationToken.None);
            Assert.Equal(WebSocketState.Open, webSocket.State);

            // Step 1: Send HELLO_SERVER
            await SendMessageAsync(webSocket, new HelloServerData());

            // Step 2: Receive HELLO_CLIENT
            var (type1, payload1) = await ReceiveMessageAsync(webSocket);
            Assert.Equal(MessageType.HELLO_CLIENT, type1);

            // Step 3: Connect to Session A
            var connectA = new ConnectData
            {
                SessionId = sessionAId,
                Name = "Ash",
                Role = PlayerRole.PLAYER
            };
            await SendMessageAsync(webSocket, connectA);

            // Step 4: Receive CONNECTED and PLAYER_INFO
            var (type2, payload2) = await ReceiveMessageAsync(webSocket);
            Assert.Equal(MessageType.CONNECTED, type2);

            var (typeInfo1, payloadInfo1) = await ReceiveMessageAsync(webSocket);
            Assert.Equal(MessageType.PLAYER_INFO, typeInfo1);

            // Step 5: Send LEAVE_SESSION
            await SendMessageAsync(webSocket, new LeaveSessionData());

            // Step 6: Receive HELLO_CLIENT (automatically sent because client left)
            var (type3, payload3) = await ReceiveMessageAsync(webSocket);
            Assert.Equal(MessageType.HELLO_CLIENT, type3);

            // Step 7: Connect to Session B (using same open WebSocket connection)
            var connectB = new ConnectData
            {
                SessionId = sessionBId,
                Name = "Ash",
                Role = PlayerRole.PLAYER
            };
            await SendMessageAsync(webSocket, connectB);

            // Step 8: Receive PLAYER_INFO and CONNECTED
            var (type4, payload4) = await ReceiveMessageAsync(webSocket);
            Assert.Equal(MessageType.PLAYER_INFO, type4);

            var (typeConnected, payloadConnected) = await ReceiveMessageAsync(webSocket);
            Assert.Equal(MessageType.CONNECTED, typeConnected);
        }

        private async Task SendMessageAsync<T>(WebSocket socket, T payload)
        {
            var msg = payload.UncheckedToMessage();
            var json = msg.ToJson();
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }

        private async Task<(MessageType, object)> ReceiveMessageAsync(WebSocket socket)
        {
            var buffer = new byte[1024 * 16];
            var result = await socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None
            );
            var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
            return json.UncheckedParseMessage();
        }
    }
}
