using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace PomomonServer.Services
{
    public class WebSocketHandler
    {
        // Thread-safe dictionary for managing all active WebSocket connections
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
                webSocket.Dispose();
                Console.WriteLine($"WebSocket connection closed: {connectionId}");
            }
        }

        // Sends a text message (UTF-8) to a specific client
        public async Task SendMessageAsync(string connectionId, string message)
        {
            if (
                _connections.TryGetValue(connectionId, out var webSocket)
                && webSocket.State == WebSocketState.Open
            )
            {
                var buffer = Encoding.UTF8.GetBytes(message);
                await webSocket.SendAsync(
                    new ArraySegment<byte>(buffer, 0, buffer.Length),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
        }

        // Sends a text message (UTF-8) to all currently connected clients
        public async Task SendMessageToAllAsync(string message)
        {
            foreach (var pair in _connections)
            {
                if (pair.Value.State == WebSocketState.Open)
                {
                    await SendMessageAsync(pair.Key, message);
                }
            }
        }

        // Main loop for receiving messages for a specific connection
        public async Task HandleWebSocketAsync(string connectionId, WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4];
            WebSocketReceiveResult? receiveResult = null;

            try
            {
                // Loop runs as long as the connection is open and no close has been requested
                do
                {
                    receiveResult = await webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        CancellationToken.None
                    );

                    // Process text messages only if no close signal has been received
                    if (
                        receiveResult.MessageType == WebSocketMessageType.Text
                        && !receiveResult.CloseStatus.HasValue
                    )
                    {
                        var message = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);
                        Console.WriteLine($"Received from {connectionId}: {message}");

                        // Interpret the message as a JSON string
                        try
                        {
                            using JsonDocument doc = JsonDocument.Parse(message);
                            // Process the JSON message - currently just echoing it back
                            await SendMessageAsync(connectionId, $"Received JSON: {message}");
                        }
                        catch (JsonException)
                        {
                            await SendMessageAsync(
                                connectionId,
                                $"Error: Received non-JSON message: {message}"
                            );
                        }
                    }
                } while (
                    !receiveResult.CloseStatus.HasValue && webSocket.State == WebSocketState.Open
                );
            }
            catch (WebSocketException ex)
                when (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely
                    || ex.WebSocketErrorCode == WebSocketError.InvalidState
                )
            {
                // Reliably catch connection aborts and invalid states
                Console.WriteLine(
                    $"Connection {connectionId} closed prematurely or in an invalid state: {ex.Message}"
                );
            }
            catch (Exception ex)
            {
                // Catch all other unexpected errors
                Console.WriteLine(
                    $"Error handling WebSocket connection {connectionId}: {ex.Message}"
                );
            }
            finally
            {
                // Ensure the connection is always cleaned up at the end
                await RemoveConnectionAsync(connectionId);
            }
        }
    }
}
