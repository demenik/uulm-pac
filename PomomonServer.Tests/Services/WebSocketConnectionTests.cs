using System.Net.WebSockets;
using System.Text;
using PomomonServer.Services;
using Xunit;

namespace PomomonServer.Tests.Services
{
    public class WebSocketConnectionTests
    {
        [Fact]
        public async Task HandleWebSocketAsync_ValidJson_ReturnsSuccessMessage()
        {
            // Arrange
            var handler = new WebSocketHandler();
            var socket = new FakeWebSocket();
            string connectionId = handler.AddConnection(socket);

            var jsonMessage = "{\"player\": \"Ash\", \"action\": \"join\"}";
            socket.AddReceiveMessage(jsonMessage);
            socket.AddCloseMessage(); // To exit the loop

            // Act
            await handler.HandleWebSocketAsync(connectionId, socket);

            // Assert
            Assert.Contains(socket.SentMessages, m => m == $"Received JSON: {jsonMessage}");
        }

        [Fact]
        public async Task HandleWebSocketAsync_InvalidJson_ReturnsErrorMessage()
        {
            // Arrange
            var handler = new WebSocketHandler();
            var socket = new FakeWebSocket();
            string connectionId = handler.AddConnection(socket);

            var invalidMessage = "This is not JSON";
            socket.AddReceiveMessage(invalidMessage);
            socket.AddCloseMessage();

            // Act
            await handler.HandleWebSocketAsync(connectionId, socket);

            // Assert
            Assert.Contains(
                socket.SentMessages,
                m => m == $"Error: Received non-JSON message: {invalidMessage}"
            );
        }

        [Fact]
        public async Task HandleWebSocketAsync_ConnectionClosedPrematurely_RemovesConnection()
        {
            // Arrange
            var handler = new WebSocketHandler();
            var socket = new FakeWebSocket();
            string connectionId = handler.AddConnection(socket);

            // Simulate an error during reception
            socket.AddReceiveError(WebSocketError.ConnectionClosedPrematurely);

            // Act
            await handler.HandleWebSocketAsync(connectionId, socket);
            await handler.SendMessageToAllAsync("Test Broadcast");

            // Assert
            Assert.DoesNotContain(socket.SentMessages, m => m == "Test Broadcast");
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

        [Fact]
        public async Task HandleWebSocketAsync_FragmentedMessage_ReconstructsFullMessage()
        {
            // Arrange
            var handler = new WebSocketHandler();
            var socket = new FakeWebSocket();
            string connectionId = handler.AddConnection(socket);

            // A message in three parts (fragments)
            var part1 = "{\"player\": \"A";
            var part2 = "sh\", \"action\": \"";
            var part3 = "join\"}";
            var fullMessage = part1 + part2 + part3;

            socket.AddReceiveFragment(part1, false);
            socket.AddReceiveFragment(part2, false);
            socket.AddReceiveFragment(part3, true); // End of message
            socket.AddCloseMessage();

            // Act
            await handler.HandleWebSocketAsync(connectionId, socket);

            // Assert
            Assert.Contains(socket.SentMessages, m => m == $"Received JSON: {fullMessage}");
        }

        [Fact]
        public async Task HandleWebSocketAsync_MessageExceedsSizeLimit_ClosesConnection()
        {
            // Arrange
            var handler = new WebSocketHandler();
            var socket = new FakeWebSocket();
            string connectionId = handler.AddConnection(socket);

            var buffer = new string('A', (1024 * 1024 * 5) + 1);
            socket.AddReceiveFragment(buffer, false);

            // Act
            await handler.HandleWebSocketAsync(connectionId, socket);

            // Assert
            Assert.Equal(WebSocketState.Closed, socket.State);
        }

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

            public void AddReceiveFragment(string fragment, bool isEndOfMessage)
            {
                var bytes = Encoding.UTF8.GetBytes(fragment);
                _receiveQueue.Enqueue(
                    new ReceiveData
                    {
                        Buffer = bytes,
                        Result = new WebSocketReceiveResult(
                            bytes.Length,
                            WebSocketMessageType.Text,
                            isEndOfMessage
                        ),
                    }
                );
            }

            public void AddReceiveError(WebSocketError error)
            {
                _receiveQueue.Enqueue(new WebSocketException(error));
            }

            public void AddCloseMessage()
            {
                _receiveQueue.Enqueue(
                    new WebSocketReceiveResult(
                        0,
                        WebSocketMessageType.Close,
                        true,
                        WebSocketCloseStatus.NormalClosure,
                        "Closing"
                    )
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
                {
                    throw ex;
                }

                if (next is ReceiveData data)
                {
                    Array.Copy(data.Buffer, 0, buffer.Array!, buffer.Offset, data.Buffer.Length);
                    return Task.FromResult(data.Result);
                }

                var result = (WebSocketReceiveResult)next;
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _state = WebSocketState.Closed;
                }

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
