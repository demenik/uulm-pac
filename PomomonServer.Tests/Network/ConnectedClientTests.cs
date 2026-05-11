using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;
using PomomonServer.Network;
using PomomonServer.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace PomomonServer.Tests.Network
{
    public class ConnectedClientTests
    {
        private readonly SessionManager _sessionManager;
        private readonly Mock<ILogger<ConnectedClient>> _loggerMock;

        public ConnectedClientTests()
        {
            _sessionManager = Helpers.CreateTestSessionManager();
            _loggerMock = new Mock<ILogger<ConnectedClient>>();
        }

        [Fact]
        public async Task ListenAsync_HandlesInvalidEnum()
        {
            // Arrange
            var socket = new FakeWebSocket();
            var playerId = Guid.NewGuid();
            var sessionId = _sessionManager.GetAvailableSessions()[0].SessionId;
            var client = new ConnectedClient(playerId, sessionId, "Ash", PlayerRole.PLAYER, socket, _sessionManager);

            // Register player in SessionManager
            await _sessionManager.TryJoinSessionAsync(client, Guid.NewGuid());

            // malformed enum value in a known type triggers the converter error.
            var malformedJson = "{\"messageType\":\"PHASE_START\"," +
                                "\"data\":{\"phase\":\"NOT_A_PHASE\"}}";
            
            socket.AddReceiveMessage(malformedJson);

            // Act
            await client.ListenAsync();

            // Assert
            Assert.Contains(socket.SentMessages, m => m.Contains("INVALID_ENUM"));
        }

        [Fact]
        public async Task ListenAsync_HandlesMalformedJson()
        {
            // Arrange
            var socket = new FakeWebSocket();
            var playerId = Guid.NewGuid();
            var sessionId = _sessionManager.GetAvailableSessions()[0].SessionId;
            var client = new ConnectedClient(playerId, sessionId, "Ash", PlayerRole.PLAYER, socket, _sessionManager);

            // Register player in SessionManager
            await _sessionManager.TryJoinSessionAsync(client, Guid.NewGuid());

            // This should trigger "Unknown messageType" which is a JsonException but not an enum error
            socket.AddReceiveMessage("{\"messageType\":\"UNKNOWN_TYPE\",\"data\":{}}");

            // Act
            await client.ListenAsync();

            // Assert
            // We expect INVALID_MESSAGE as messageType
            Assert.Contains(socket.SentMessages, m => m.Contains("INVALID_MESSAGE"));
        }

        [Fact]
        public void SchemaGenerator_GenerateAll_RunsWithoutError()
        {
            // Act & Assert
            // This runs the generator. It will write files to ../config/ relative to the test bin.
            // We just ensure it doesn't crash.
            PomomonServer.Tools.SchemaGenerator.GenerateAll();
        }

        [Fact]
        public async Task RecordViolationAsync_KicksPlayerAfterThreshold()
        {
            // Arrange
            var socket = new FakeWebSocket();
            var playerId = Guid.NewGuid();
            var sessionId = _sessionManager.GetAvailableSessions()[0].SessionId;
            var client = new ConnectedClient(playerId, sessionId, "Ash", PlayerRole.PLAYER, socket, _sessionManager);

            // Register player in SessionManager
            await _sessionManager.TryJoinSessionAsync(client, Guid.NewGuid());

            // Act - Record many violations
            for (int i = 0; i < 11; i++)
            {
                await client.RecordViolationAsync(ErrorCode.TIMEOUT_ERROR, "Test");
            }

            // Assert
            Assert.Contains(socket.SentMessages, m => m.Contains("KICKED"));
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

        [Fact]
        public async Task SendErrorAsync_Works()
        {
            // Arrange
            var socket = new FakeWebSocket();
            var client = new ConnectedClient(Guid.NewGuid(), Guid.NewGuid(), "Ash", PlayerRole.PLAYER, socket, _sessionManager);

            // Act
            await client.SendErrorAsync(ErrorCode.FORBIDDEN_PHASE_ACTION, "Custom Reason");

            // Assert
            Assert.Contains(socket.SentMessages, m => m.Contains("ERROR") && m.Contains("Custom Reason"));
        }

        [Fact]
        public async Task DisconnectAsync_ClosesSocket()
        {
            // Arrange
            var socket = new FakeWebSocket();
            var client = new ConnectedClient(Guid.NewGuid(), Guid.NewGuid(), "Ash", PlayerRole.PLAYER, socket, _sessionManager);

            // Act
            await client.DisconnectAsync("Go away");

            // Assert
            Assert.Equal(WebSocketState.Closed, socket.State);
        }
    }
}
