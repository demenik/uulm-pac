using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PomomonServer.Models;
using Xunit;

namespace PomomonServer.Tests.Network
{
    public class HandshakeIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public HandshakeIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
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
            var helloServerMsg = new HelloServerData().ToMessage();
            var json = JsonSerializer.Serialize(helloServerMsg);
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
            using var doc = JsonDocument.Parse(responseJson);

            var receivedType = doc.RootElement.GetProperty("messageType").GetString();
            Assert.Equal("HELLO_CLIENT", receivedType);

            var payload = doc
                .RootElement.GetProperty("data")
                .Deserialize<HelloClientData>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

            Assert.NotNull(payload);
            Assert.NotNull(payload.Sessions);
        }
    }
}
