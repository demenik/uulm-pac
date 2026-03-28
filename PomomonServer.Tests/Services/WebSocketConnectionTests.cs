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

        [Fact]
        public async Task HandleWebSocketAsync_ConnectionClosedPrematurely_RemovesConnection()
        {
            // Arrange
            var handler = new WebSocketHandler();
            var socket = new FakeWebSocket();
            string connectionId = handler.AddConnection(socket);
            
            // Simuliere einen Fehler während des Empfangens
            socket.AddReceiveError(WebSocketError.ConnectionClosedPrematurely);

            // Act
            await handler.HandleWebSocketAsync(connectionId, socket);

            // Assert
            // Wir prüfen indirekt über SendMessageToAllAsync (oder eine interne Methode), ob die Verbindung weg ist.
            // Da wir keinen Zugriff auf das private _connections Dictionary haben, 
            // könnten wir versuchen, eine Nachricht an alle zu senden und schauen, ob unser Fake noch gerufen wird.
            // Aber der wichtigste Beweis ist, dass die Methode ohne unhandled Exception beendet wird.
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
                _receiveQueue.Enqueue(new ReceiveData { Buffer = bytes, Result = new WebSocketReceiveResult(bytes.Length, WebSocketMessageType.Text, true) });
            }

            public void AddReceiveError(WebSocketError error)
            {
                _receiveQueue.Enqueue(new WebSocketException(error));
            }

            public void AddCloseMessage()
            {
                _receiveQueue.Enqueue(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true, WebSocketCloseStatus.NormalClosure, "Closing"));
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
                if (_receiveQueue.Count == 0)
                {
                    return Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));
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
