using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json;
using PomomonServer.Models;
using PomomonServer.Network;
using Xunit;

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

            var session = new Session(sessionId);

            typeof(Session)
                .GetProperty("BoardConfig", BindingFlags.Public | BindingFlags.Instance)
                ?.SetValue(session, BoardConfig.Default);

            typeof(Session)
                .GetProperty("MatchConfig", BindingFlags.Public | BindingFlags.Instance)
                ?.SetValue(session, MatchConfig.Default);

            sessions.TryAdd(sessionId, new Session(sessionId));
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
            var sessionManager = new SessionManager();
            var sessionId = Guid.NewGuid();
            InjectTestSession(sessionManager, sessionId);

            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            // First message: HELLO_SERVER
            socket.AddReceiveMessage(
                JsonSerializer.Serialize(new HelloServerData().UncheckedToMessage())
            );

            // Second message: CONNECT
            var connectMsg = new ConnectData
            {
                SessionId = sessionId,
                Name = "Ash",
                Role = PlayerRole.PLAYER,
            }.UncheckedToMessage();
            socket.AddReceiveMessage(JsonSerializer.Serialize(connectMsg));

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
            var sessionManager = new SessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            // Send HELLO_SERVER
            socket.AddReceiveMessage(
                JsonSerializer.Serialize(new HelloServerData().UncheckedToMessage())
            );

            // Send CONNECT for a session, that does not exist
            var connectMsg = new ConnectData
            {
                SessionId = Guid.NewGuid(),
                Name = "Ash",
                Role = PlayerRole.PLAYER,
            }.UncheckedToMessage();
            socket.AddReceiveMessage(JsonSerializer.Serialize(connectMsg));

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
            var sessionManager = new SessionManager();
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
            reconnectSocket.AddReceiveMessage(JsonSerializer.Serialize(reconnectMsg));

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
            var sessionManager = new SessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            // Send PAUSE_REQUEST without handshake
            var invalidFirstMsg = new PauseRequestData { Pause = true }.UncheckedToMessage();
            socket.AddReceiveMessage(JsonSerializer.Serialize(invalidFirstMsg));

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
            var sessionManager = new SessionManager();
            var handshakeService = new ConnectionHandshakeService(sessionManager);
            var socket = new FakeWebSocket();

            socket.AddReceiveMessage("{ This is totally broken JSON ");

            // Act
            await handshakeService.HandleNewConnectionAsync(socket);

            // Assert
            Assert.True(ContainsMessageType(socket.SentMessages, "ERROR"));
        }

        // ==============
        // FAKE WEBSOCKET
        // ==============
        private class FakeWebSocket : WebSocket
        {
            private readonly List<string> _sentMessages = new();
            private readonly Queue<object> _receiveQueue = new();
            private WebSocketState _state = WebSocketState.Open;

            public IReadOnlyList<string> SentMessages => _sentMessages;

            public void AddReceiveMessage(string message)
            {
                var bytes = Encoding.UTF8.GetBytes(message);
                _receiveQueue.Enqueue(
                    new ReceiveData
                    {
                        Buffer = bytes,
                        Result = new WebSocketReceiveResult(
                            bytes.Length,
                            WebSocketMessageType.Text,
                            true
                        ),
                    }
                );
            }

            public override WebSocketState State => _state;
            public override string? SubProtocol => null;
            public override string? CloseStatusDescription => null;
            public override WebSocketCloseStatus? CloseStatus => null;

            public override Task SendAsync(
                ArraySegment<byte> buffer,
                WebSocketMessageType messageType,
                bool endOfMessage,
                CancellationToken cancellationToken
            )
            {
                var message = Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count);
                _sentMessages.Add(message);
                return Task.CompletedTask;
            }

            public override Task<WebSocketReceiveResult> ReceiveAsync(
                ArraySegment<byte> buffer,
                CancellationToken cancellationToken
            )
            {
                if (_receiveQueue.Count == 0)
                {
                    return Task.FromResult(
                        new WebSocketReceiveResult(0, WebSocketMessageType.Close, true)
                    );
                }

                var next = _receiveQueue.Dequeue();
                if (next is WebSocketException ex)
                    throw ex;

                if (next is ReceiveData data)
                {
                    int count = Math.Min(buffer.Count, data.Buffer.Length);
                    Array.Copy(data.Buffer, 0, buffer.Array!, buffer.Offset, count);
                    return Task.FromResult(
                        new WebSocketReceiveResult(
                            count,
                            data.Result.MessageType,
                            data.Result.EndOfMessage
                        )
                    );
                }

                var result = (WebSocketReceiveResult)next;
                if (result.MessageType == WebSocketMessageType.Close)
                    _state = WebSocketState.Closed;
                return Task.FromResult(result);
            }

            private class ReceiveData
            {
                public byte[] Buffer { get; set; } = null!;
                public WebSocketReceiveResult Result { get; set; } = null!;
            }

            public override Task CloseAsync(
                WebSocketCloseStatus closeStatus,
                string? statusDescription,
                CancellationToken cancellationToken
            )
            {
                _state = WebSocketState.Closed;
                return Task.CompletedTask;
            }

            public override Task CloseOutputAsync(
                WebSocketCloseStatus closeStatus,
                string? statusDescription,
                CancellationToken cancellationToken
            ) => Task.CompletedTask;

            public override void Abort() { }

            public override void Dispose() { }
        }
    }
}
