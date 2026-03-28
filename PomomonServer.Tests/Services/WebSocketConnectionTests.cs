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
            Assert.Contains(socket.SentMessages, m => m == $"Error: Received non-JSON message: {invalidMessage}");
        }

        private class FakeWebSocket : WebSocket
        {
            private readonly List<string> _sentMessages = new();
            private readonly Queue<WebSocketReceiveResult> _receiveResults = new();
            private readonly Queue<byte[]> _receiveBuffers = new();
            private WebSocketState _state = WebSocketState.Open;

            public IReadOnlyList<string> SentMessages => _sentMessages;

            public void AddReceiveMessage(string message)
            {
                var bytes = Encoding.UTF8.GetBytes(message);
                _receiveBuffers.Enqueue(bytes);
                _receiveResults.Enqueue(new WebSocketReceiveResult(bytes.Length, WebSocketMessageType.Text, true));
            }

            public void AddCloseMessage()
            {
                _receiveResults.Enqueue(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true, WebSocketCloseStatus.NormalClosure, "Closing"));
            }

            public override WebSocketState State => _state;
            public override string? SubProtocol => null;
            public override string? CloseStatusDescription => null;
            public override WebSocketCloseStatus? CloseStatus => null;

            public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
            {
                var message = Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count);
                _sentMessages.Add(message);
                return Task.CompletedTask;
            }

            public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
            {
                if (_receiveResults.Count == 0)
                {
                    return Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));
                }

                var result = _receiveResults.Dequeue();
                if (result.MessageType != WebSocketMessageType.Close)
                {
                    var data = _receiveBuffers.Dequeue();
                    Array.Copy(data, 0, buffer.Array!, buffer.Offset, data.Length);
                }
                else
                {
                    _state = WebSocketState.Closed;
                }

                return Task.FromResult(result);
            }

            public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
            {
                _state = WebSocketState.Closed;
                return Task.CompletedTask;
            }

            public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
            public override void Abort() { }
            public override void Dispose() { }
        }
    }
}
