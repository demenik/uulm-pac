using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonServer.Models;
using Microsoft.Extensions.Options;

public enum ClientRole
{
    Player,
    Spectator,
    AI
}

public class ClientConnection
{
    public required string Id { get; init; }
    public required WebSocket Socket { get; init; }
    public required ClientRole Role { get; init; }
}

public class WebSocketHandler
{
    private readonly IOptionsMonitor<BoardConfig> _boardConfig;

    // Thread-safe dictionary for managing all active WebSocket connections
    private ConcurrentDictionary<string, ClientConnection> _connections =
        new ConcurrentDictionary<string, ClientConnection>();

    public WebSocketHandler(IOptionsMonitor<BoardConfig> boardConfig)
    {
        _boardConfig = boardConfig;
    }

    // Registers a new connection, generates a unique ID, and stores it
    public async Task<string?> AddConnectionAsync(WebSocket webSocket, ClientRole role)
    {
        // Limit players (Player and AI). 
        // TODO: This should be based on the number of starting areas defined in the editor.
        // Since the editor is not yet implemented, we use a fixed limit of 4 players for now.
        if (role == ClientRole.Player || role == ClientRole.AI)
        {
            const int maxPlayers = 4;
            int currentPlayerCount = _connections.Values.Count(c =>
                c.Role == ClientRole.Player || c.Role == ClientRole.AI
            );

            if (currentPlayerCount >= maxPlayers)
            {
                Console.WriteLine(
                    $"Connection rejected: Max players ({maxPlayers}) reached (Editor placeholder)."
                );
                return null;
            }
        }

        string connectionId = Guid.NewGuid().ToString();
        var connection = new ClientConnection
        {
            Id = connectionId,
            Socket = webSocket,
            Role = role
        };

        _connections.TryAdd(connectionId, connection);
        Console.WriteLine($"WebSocket connection established: {connectionId} as {role}");

        // Notify all clients about the new member in JSON format
        await SendMessageToAllAsync(JsonSerializer.Serialize(new
        {
            @event = "client_joined",
            role = role.ToString(),
            connectionId = connectionId
        }));

        return connectionId;
    }

    // Removes a connection by its ID and properly closes the socket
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
            await SendMessageToAllAsync(JsonSerializer.Serialize(new
            {
                @event = "client_left",
                role = connection.Role.ToString(),
                connectionId = connectionId
            }));
        }
    }

    // Sends a text message (UTF-8) to a specific client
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

    // Sends a text message (UTF-8) to all currently connected clients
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
                        await SendMessageAsync(
                            connectionId,
                            JsonSerializer.Serialize(new
                            {
                                @event = "echo",
                                received = message
                            })
                        );
                    }
                    catch (JsonException)
                    {
                        await SendMessageAsync(
                            connectionId,
                            JsonSerializer.Serialize(new
                            {
                                @event = "error",
                                message = "Received non-JSON message",
                                received = message
                            })
                        );
                    }
                }
            } while (!receiveResult.CloseStatus.HasValue && webSocket.State == WebSocketState.Open);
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
            Console.WriteLine($"Error handling WebSocket connection {connectionId}: {ex.Message}");
        }
        finally
        {
            // Ensure the connection is always cleaned up at the end
            await RemoveConnectionAsync(connectionId);
        }
    }
}
