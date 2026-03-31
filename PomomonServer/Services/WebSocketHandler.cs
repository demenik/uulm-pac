using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PomomonServer.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Specifies the role of a connected client.
    /// </summary>
    public enum ClientRole
    {
        /// <summary>
        /// A player who can participate in the game.
        /// </summary>
        Player,

        /// <summary>
        /// A spectator who can only watch the game.
        /// </summary>
        Spectator,

        /// <summary>
        /// An AI-controlled player.
        /// </summary>
        AI,
    }

    /// <summary>
    /// Represents an active client connection.
    /// </summary>
    public class ClientConnection
    {
        /// <summary>
        /// Gets the unique identifier of the connection.
        /// </summary>
        public required string Id { get; init; }

        /// <summary>
        /// Gets the underlying WebSocket instance.
        /// </summary>
        public required WebSocket Socket { get; init; }

        /// <summary>
        /// Gets the role assigned to this client.
        /// </summary>
        public required ClientRole Role { get; init; }
    }

    /// <summary>
    /// Manages WebSocket connections, including registration, message broadcasting, and lifecycle handling.
    /// </summary>
    public class WebSocketHandler
    {
        private readonly IOptionsMonitor<BoardConfig> _boardConfig;

        // Thread-safe dictionary for managing all active WebSocket connections
        private ConcurrentDictionary<string, ClientConnection> _connections =
            new ConcurrentDictionary<string, ClientConnection>();

        /// <summary>
        /// Initializes a new instance of the <see cref="WebSocketHandler"/> class.
        /// </summary>
        /// <param name="boardConfig">The board configuration monitor.</param>
        public WebSocketHandler(IOptionsMonitor<BoardConfig> boardConfig)
        {
            _boardConfig = boardConfig;
        }

        /// <summary>
        /// Registers a new connection, generates a unique ID, and stores it.
        /// </summary>
        /// <param name="webSocket">The WebSocket connection to add.</param>
        /// <param name="role">The role of the connecting client.</param>
        /// <returns>A unique connection ID if the connection was accepted; otherwise, <c>null</c>.</returns>
        public async Task<string?> AddConnectionAsync(WebSocket webSocket, ClientRole role)
        {
            // Limit players (Player and AI).
            if (role == ClientRole.Player || role == ClientRole.AI)
            {
                int maxPlayers = BoardConfigService.GetMaxPlayers(_boardConfig.CurrentValue);
                int currentPlayerCount = _connections.Values.Count(c =>
                    c.Role == ClientRole.Player || c.Role == ClientRole.AI
                );

                if (currentPlayerCount >= maxPlayers)
                {
                    Console.WriteLine(
                        $"Connection rejected: Max players ({maxPlayers}) reached."
                    );
                    return null;
                }
            }

            string connectionId = Guid.NewGuid().ToString();
            var connection = new ClientConnection
            {
                Id = connectionId,
                Socket = webSocket,
                Role = role,
            };

            _connections.TryAdd(connectionId, connection);
            Console.WriteLine($"WebSocket connection established: {connectionId} as {role}");

            // Notify all clients about the new member in JSON format
            await SendMessageToAllAsync(
                JsonSerializer.Serialize(
                    new
                    {
                        @event = "client_joined",
                        role = role.ToString(),
                        connectionId = connectionId,
                    }
                )
            );

            return connectionId;
        }

        /// <summary>
        /// Removes a connection by its ID and properly closes the socket.
        /// </summary>
        /// <param name="connectionId">The unique ID of the connection to remove.</param>
        /// <returns>A task that represents the asynchronous removal operation.</returns>
        public async Task RemoveConnectionAsync(string connectionId)
        {
            _connections.TryRemove(connectionId, out var connection);
            if (connection != null)
            {
                var webSocket = connection.Socket;
                // Close the socket only if it has not been fully closed yet
                if (
                    webSocket.State == WebSocketState.Open
                    || webSocket.State == WebSocketState.CloseReceived
                )
                {
                    try
                    {
                        await webSocket.CloseAsync(
                            WebSocketCloseStatus.NormalClosure,
                            "Closed by the WebSocketHandler",
                            CancellationToken.None
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Warning: Failed to close WebSocket: {ex.Message}");
                    }
                }
                webSocket.Dispose();
                Console.WriteLine($"WebSocket connection closed: {connectionId}");

                // Notify all clients about the departure in JSON format
                await SendMessageToAllAsync(
                    JsonSerializer.Serialize(
                        new
                        {
                            @event = "client_left",
                            role = connection.Role.ToString(),
                            connectionId = connectionId,
                        }
                    )
                );
            }
        }

        /// <summary>
        /// Sends a text message (UTF-8) to a specific client.
        /// </summary>
        /// <param name="connectionId">The unique ID of the recipient connection.</param>
        /// <param name="message">The string message to send.</param>
        /// <returns>A task that represents the asynchronous send operation.</returns>
        public async Task SendMessageAsync(string connectionId, string message)
        {
            if (
                _connections.TryGetValue(connectionId, out var connection)
                && connection.Socket.State == WebSocketState.Open
            )
            {
                var buffer = Encoding.UTF8.GetBytes(message);
                await connection.Socket.SendAsync(
                    new ArraySegment<byte>(buffer, 0, buffer.Length),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
        }

        /// <summary>
        /// Sends a text message (UTF-8) to all currently connected clients.
        /// </summary>
        /// <param name="message">The string message to send.</param>
        /// <returns>A task that represents the asynchronous broadcast operation.</returns>
        public async Task SendMessageToAllAsync(string message)
        {
            foreach (var pair in _connections)
            {
                if (pair.Value.Socket.State == WebSocketState.Open)
                {
                    await SendMessageAsync(pair.Key, message);
                }
            }
        }

        /// <summary>
        /// Main loop for receiving messages for a specific connection.
        /// </summary>
        /// <param name="connectionId">The unique ID of the connection to handle.</param>
        /// <param name="webSocket">The WebSocket instance to listen on.</param>
        /// <returns>A task that represents the asynchronous handling loop.</returns>
        public async Task HandleWebSocketAsync(string connectionId, WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4];

            try
            {
                // Loop runs as long as the connection is open
                while (webSocket.State == WebSocketState.Open)
                {
                    using var ms = new MemoryStream();
                    WebSocketReceiveResult receiveResult;

                    do
                    {
                        receiveResult = await webSocket.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            CancellationToken.None
                        );

                        if (receiveResult.MessageType == WebSocketMessageType.Close)
                        {
                            await webSocket.CloseAsync(
                                WebSocketCloseStatus.NormalClosure,
                                "Closed by the client",
                                CancellationToken.None
                            );
                            return;
                        }

                        ms.Write(buffer, 0, receiveResult.Count);
                    } while (!receiveResult.EndOfMessage);

                    ms.Seek(0, SeekOrigin.Begin);

                    if (receiveResult.MessageType == WebSocketMessageType.Text)
                    {
                        using var reader = new StreamReader(ms, Encoding.UTF8);
                        var message = await reader.ReadToEndAsync();
                        Console.WriteLine($"Received from {connectionId}: {message}");

                        try
                        {
                            using JsonDocument doc = JsonDocument.Parse(message);
                            // Process the JSON message
                            await SendMessageAsync(
                                connectionId,
                                JsonSerializer.Serialize(new { @event = "echo", received = message })
                            );
                        }
                        catch (JsonException)
                        {
                            await SendMessageAsync(
                                connectionId,
                                JsonSerializer.Serialize(
                                    new
                                    {
                                        @event = "error",
                                        message = "Received non-JSON message",
                                        received = message,
                                    }
                                )
                            );
                        }
                    }
                }
            }
            catch (WebSocketException ex)
                when (ex.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely
                    || ex.WebSocketErrorCode == WebSocketError.InvalidState
                )
            {
                Console.WriteLine(
                    $"Connection {connectionId} closed prematurely or in an invalid state: {ex.Message}"
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling WebSocket connection {connectionId}: {ex.Message}");
            }
            finally
            {
                await RemoveConnectionAsync(connectionId);
            }
        }
    }
}
