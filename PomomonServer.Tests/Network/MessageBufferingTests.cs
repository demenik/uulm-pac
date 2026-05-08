using System.Net.WebSockets;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class MessageBufferingTests
    {
        private readonly FakeWebSocket _fakeSocket;
        private readonly SessionManager _sessionManager;
        private readonly ConnectedClient _client;

        public MessageBufferingTests()
        {
            _fakeSocket = new FakeWebSocket();
            _sessionManager = Helpers.CreateTestSessionManager();
            _client = new ConnectedClient(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "TestPlayer",
                PlayerRole.PLAYER,
                _fakeSocket,
                _sessionManager,
                handshakeCompleted: false // Enable buffering
            );
        }

        [Fact]
        public async Task Messages_AreBuffered_UntilHandshakeIsComplete()
        {
            // Arrange
            var payload1 = new ErrorData { Code = ErrorCode.NAME_ALREADY_TAKEN, Reason = "First" };
            var payload2 = new ErrorData { Code = ErrorCode.MAX_PLAYER_COUNT_REACHED, Reason = "Second" };

            // Act: Send messages while handshake is incomplete
            await _client.SendAsync(payload1);
            await _client.SendAsync(payload2);

            // Assert: Socket should not have received any messages yet
            Assert.Empty(_fakeSocket.SentMessages);

            // Act: Complete handshake
            await _client.CompleteHandshakeAsync();

            // Assert: Socket should now have received both messages in order
            Assert.Equal(2, _fakeSocket.SentMessages.Count);
            Assert.Contains("ERROR", _fakeSocket.SentMessages[0]);
            Assert.Contains("First", _fakeSocket.SentMessages[0]);
            Assert.Contains("ERROR", _fakeSocket.SentMessages[1]);
            Assert.Contains("Second", _fakeSocket.SentMessages[1]);
        }

        [Fact]
        public async Task Messages_SentAfterHandshake_AreNotBuffered()
        {
            // Arrange
            await _client.CompleteHandshakeAsync();
            var payload = new ErrorData { Code = ErrorCode.NAME_ALREADY_TAKEN, Reason = "Immediate" };

            // Act
            await _client.SendAsync(payload);

            // Assert
            Assert.Single(_fakeSocket.SentMessages);
            Assert.Contains("ERROR", _fakeSocket.SentMessages[0]);
            Assert.Contains("Immediate", _fakeSocket.SentMessages[0]);
        }

        [Fact]
        public async Task ConnectionHandshake_MaintainsOrder_ConnectedBeforeBroadcast()
        {
            // Send a payload (using ErrorCode to keep it simple)
            var playerInfo = new ErrorData { Code = ErrorCode.NAME_ALREADY_TAKEN, Reason = "Broadcast" };
            await _client.SendAsync(playerInfo);

            // Handshake service sends CONNECTED response
            var connectedData = new ConnectedData { PlayerId = _client.PlayerId, ReconnectToken = Guid.NewGuid() };

            // Simulating SendRawAsync from HandshakeService (which bypasses ConnectedClient.SendAsync)
            var json = connectedData.UncheckedToMessage().ToJson();
            await _fakeSocket.SendAsync(
                new ArraySegment<byte>(System.Text.Encoding.UTF8.GetBytes(json)),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );

            await _client.CompleteHandshakeAsync();

            // Assert
            Assert.Equal(2, _fakeSocket.SentMessages.Count);

            // First message is CONNECTED
            Assert.Contains("CONNECTED", _fakeSocket.SentMessages[0]);

            // Second message is the buffered ERROR
            Assert.Contains("ERROR", _fakeSocket.SentMessages[1]);
            Assert.Contains("Broadcast", _fakeSocket.SentMessages[1]);
        }
    }
}
