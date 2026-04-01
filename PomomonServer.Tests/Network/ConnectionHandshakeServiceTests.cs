using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class ConnectionHandshakeServiceTests
    {
        private void InjectTestSession(SessionManager manager, Guid sessionId)
        {
            var sessionsField = typeof(SessionManager).GetField(
                "_sessions",
                BindingFlags.NonPublic | BindingFlags.Instance
            );
            var sessions = (System.Collections.Concurrent.ConcurrentDictionary<Guid, Session>)
                sessionsField!.GetValue(manager)!;

            var session = new Session(sessionId, MatchConfig.Default, BoardConfig.Default, 10);
            sessions.TryAdd(sessionId, session);
        }

        private bool ContainsMessageType(IReadOnlyList<string> messages, string expectedType)
        {
            foreach (var m in messages)
            {
                try
                {
                    using var doc = JsonDocument.Parse(m);
                    if (
                        doc.RootElement.TryGetProperty("messageType", out var e)
                        && e.GetString() == expectedType
                    )
                        return true;
                }
                catch
                {
                    /* Ignore */
                }
            }
            return false;
        }

        [Fact]
        public async Task Handshake_PathA_Success_ReturnsConnected()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var sessionId = Guid.NewGuid();
            InjectTestSession(sessionManager, sessionId);

            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            // First message: HELLO_SERVER
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());

            // Second message: CONNECT
            var connectMsg = new ConnectData
            {
                SessionId = sessionId,
                Name = "Ash",
                Role = PlayerRole.PLAYER,
            }.UncheckedToMessage();
            socket.AddReceiveMessage(connectMsg.ToJson());

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(
                ContainsMessageType(socket.SentMessages, "HELLO_CLIENT"),
                "Server did not send HELLO_CLIENT."
            );
            Assert.True(
                ContainsMessageType(socket.SentMessages, "CONNECTED"),
                "Server did not send CONNECTED."
            );
        }

        [Fact]
        public async Task Handshake_PathA_InvalidSession_ReturnsError()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            // Send HELLO_SERVER
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());

            // Send CONNECT for a session, that does not exist
            var connectMsg = new ConnectData
            {
                SessionId = Guid.NewGuid(),
                Name = "Ash",
                Role = PlayerRole.PLAYER,
            }.UncheckedToMessage();
            socket.AddReceiveMessage(connectMsg.ToJson());

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "ERROR"));
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

        [Fact]
        public async Task Handshake_PathB_ValidReconnect_ReturnsConnected()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var sessionId = Guid.NewGuid();
            var playerId = Guid.NewGuid();
            var token = Guid.NewGuid();

            InjectTestSession(sessionManager, sessionId);

            // Simulate a player that was connected before
            var mockClient = new ConnectedClient(
                playerId,
                sessionId,
                "Ash",
                PlayerRole.PLAYER,
                new FakeWebSocket()
            );
            await sessionManager.TryJoinSessionAsync(mockClient, token);

            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var reconnectSocket = new FakeWebSocket();

            // First message: RECONNECT
            var reconnectMsg = new ReconnectData
            {
                SessionId = sessionId,
                PlayerId = playerId,
                ReconnectToken = token,
            }.UncheckedToMessage();
            reconnectSocket.AddReceiveMessage(reconnectMsg.ToJson());

            // Act
            await handshakeService.HandleNewConnectionAsync(reconnectSocket);

            // Assert
            Assert.True(
                ContainsMessageType(reconnectSocket.SentMessages, "CONNECTED"),
                "Reconnect failed."
            );
        }

        [Fact]
        public async Task Handshake_InvalidFirstMessage_ReturnsError()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            // Send PAUSE_REQUEST without handshake
            var invalidFirstMsg = new PauseRequestData { Pause = true }.UncheckedToMessage();
            socket.AddReceiveMessage(invalidFirstMsg.ToJson());

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "ERROR"));
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

        [Fact]
        public async Task Handshake_MalformedJson_ReturnsInvalidEnumError()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            socket.AddReceiveMessage("{ This is totally broken JSON ");

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "ERROR"));
        }
    }
}
