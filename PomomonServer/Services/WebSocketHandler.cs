using System.Collections.Concurrent;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace PomomonServer.Services
{
    public class WebSocketHandler
    {
        private ConcurrentDictionary<string, WebSocket> _connections =
            new ConcurrentDictionary<string, WebSocket>();

        // Registers a new connection, generates a unique ID, and stores it
        public string AddConnection(WebSocket webSocket)
        {
            string connectionId = Guid.NewGuid().ToString();
            _connections.TryAdd(connectionId, webSocket);
            Console.WriteLine($"WebSocket connection established: {connectionId}");
            return connectionId;
        }

        // Removes a connection by its ID and properly closes the socket
        public async Task RemoveConnectionAsync(string connectionId)
        {
            _connections.TryRemove(connectionId, out var webSocket);
            if (webSocket != null)
            {
                try
                {
                    // Close the socket only if it has not been fully closed yet
                    if (
                        webSocket.State == WebSocketState.Open
                        || webSocket.State == WebSocketState.CloseReceived
                    )
                    {
                        await webSocket.CloseAsync(
                            WebSocketCloseStatus.NormalClosure,
                            "Closed by the WebSocketHandler",
                            CancellationToken.None
                        );
                    }
                }
                catch (WebSocketException)
                {
                    // Ignore exceptions during closure to ensure we proceed to dispose
                }
                finally
                {
                    webSocket.Dispose();
                    Console.WriteLine($"WebSocket connection closed: {connectionId}");
                }
            }
        }

        private async Task SendMessageInternalAsync(WebSocket webSocket, string message)
        {
            var buffer = Encoding.UTF8.GetBytes(message);
            await webSocket.SendAsync(
                new ArraySegment<byte>(buffer, 0, buffer.Length),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }

        // Sends a text message (UTF-8) to a specific client
        public async Task SendMessageAsync(string connectionId, string message)
        {
            if (
                _connections.TryGetValue(connectionId, out var webSocket)
                && webSocket.State == WebSocketState.Open
            )
            {
                await SendMessageInternalAsync(webSocket, message);
            }
        }

        // Sends a text message (UTF-8) to all currently connected clients
        public async Task SendMessageToAllAsync(string message)
        {
            var tasks = _connections
                .Where(pair => pair.Value.State == WebSocketState.Open)
                .Select(pair => SendMessageInternalAsync(pair.Value, message));

            await Task.WhenAll(tasks);
        }

        // Main loop for receiving messages for a specific connection
        public async Task HandleWebSocketAsync(string connectionId, WebSocket webSocket)
        {
            // 4 KB buffer for reading message segments
            var buffer = new byte[1024 * 4];
            using var ms = new MemoryStream();

            try
            {
                // Continuous loop as long as the client is connected
                while (webSocket.State == WebSocketState.Open)
                {
                    // MemoryStream to accumulate fragments of a single message
                    ms.SetLength(0);
                    WebSocketReceiveResult receiveResult;

                    // Inner loop: Read segments until EndOfMessage is true
                    do
                    {
                        receiveResult = await webSocket.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            CancellationToken.None
                        );

                        // Handle closure request from client
                        if (receiveResult.MessageType == WebSocketMessageType.Close)
                        {
                            await RemoveConnectionAsync(connectionId);
                            return;
                        }

                        // Write the current segment into the memory buffer
                        ms.Write(buffer, 0, receiveResult.Count);

                        // Safety check: Prevent memory exhaustion if a message is too large
                        if (ms.Length > 1024 * 1024 * 5) // Example: 5 MB limit
                        {
                            throw new InvalidOperationException(
                                "Message size exceeded the allowed limit."
                            );
                        }
                    } while (!receiveResult.EndOfMessage);

                    // Process the complete message once all fragments are received
                    if (receiveResult.MessageType == WebSocketMessageType.Text)
                    {
                        ms.Seek(0, SeekOrigin.Begin);
                        using var reader = new StreamReader(ms, Encoding.UTF8);
                        string message = await reader.ReadToEndAsync();

                        Console.WriteLine($"Received full message from {connectionId}: {message}");

                        try
                        {
                            using JsonDocument doc = JsonDocument.Parse(message);
                            await SendMessageAsync(connectionId, $"Received JSON: {message}");
                        }
                        catch (JsonException)
                        {
                            await SendMessageAsync(
                                connectionId,
                                $"Error: Received non-JSON message: {message}"
                            );

                            Console.WriteLine(
                                $"Protocol violation by {connectionId}: Non-JSON message."
                            );

                            await webSocket.CloseAsync(
                                WebSocketCloseStatus.PolicyViolation,
                                "Invalid JSON",
                                CancellationToken.None
                            );
                            break;
                        }
                    }
                }
            }
            catch (WebSocketException ex)
            {
                Console.WriteLine($"Network error with {connectionId}: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"General error handling {connectionId}: {ex.Message}");
            }
            finally
            {
                await RemoveConnectionAsync(connectionId);
            }
        }
    }
}
