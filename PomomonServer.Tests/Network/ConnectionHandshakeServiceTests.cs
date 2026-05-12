using System.Net.WebSockets;
using System.Text.Json;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class ConnectionHandshakeServiceTests
    {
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
            var sessionId = sessionManager.GetAvailableSessions()[0].SessionId;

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
            var sessionId = sessionManager.GetAvailableSessions()[0].SessionId;
            var playerId = Guid.NewGuid();
            var token = Guid.NewGuid();

            // Simulate a player that was connected before
            var mockClient = new ConnectedClient(
                playerId,
                sessionId,
                "Ash",
                PlayerRole.PLAYER,
                new FakeWebSocket(),
                sessionManager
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
        public async Task Handshake_PathA_UnexpectedMessageAfterHello_ReturnsInvalidMessage()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());
            socket.AddReceiveMessage(new ReadyData().UncheckedToMessage().ToJson()); // Unexpected READY instead of CONNECT

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "INVALID_MESSAGE"));
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

        [Fact]
        public async Task Handshake_PathB_KickedPlayer_ReturnsError()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var sessionId = sessionManager.GetAvailableSessions()[0].SessionId;
            var playerId = Guid.NewGuid();
            var token = Guid.NewGuid();

            var mockClient = new ConnectedClient(playerId, sessionId, "Kicked", PlayerRole.PLAYER, new FakeWebSocket(), sessionManager);
            await sessionManager.TryJoinSessionAsync(mockClient, token);

            // Kick the player (simulate)
            var infoField = typeof(SessionManager).GetField("_playerInfos", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var infoMap = (System.Collections.Concurrent.ConcurrentDictionary<Guid, PlayerInfo>)infoField!.GetValue(sessionManager)!;
            infoMap[playerId] = infoMap[playerId] with { IsKicked = true };

            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();
            var reconnectData = new ReconnectData
            {
                SessionId = sessionId,
                PlayerId = playerId,
                ReconnectToken = token
            };
            socket.AddReceiveMessage(reconnectData.UncheckedToMessage().ToJson());

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "ERROR"));
            var errorMsg = socket.SentMessages.First(m => m.Contains("ERROR"));
            Assert.Contains("KICKED", errorMsg);
        }

        [Fact]
        public async Task Handshake_PathB_InvalidToken_ReturnsError()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var sessionId = sessionManager.GetAvailableSessions()[0].SessionId;
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            socket.AddReceiveMessage(new ReconnectData { SessionId = sessionId, PlayerId = Guid.NewGuid(), ReconnectToken = Guid.NewGuid() }.UncheckedToMessage().ToJson());

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "ERROR"));
        }

        [Fact]
        public async Task Handshake_MalformedJson_ReturnsInvalidMessage()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            socket.AddReceiveMessage("{\"invalid\": \"json\""); // Malformed

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "INVALID_MESSAGE"));
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

        [Fact]
        public async Task Handshake_WebSocketClosedBeforeHandshake_ReturnsGracefully()
        {
            // Arrange
            var sessionManager = Helpers.CreateTestSessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket(); // No messages added = returns Close on first receive

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.Empty(socket.SentMessages);
        }
    }
}
