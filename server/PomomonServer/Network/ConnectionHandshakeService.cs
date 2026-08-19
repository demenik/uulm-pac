using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonShared.Models;
using PomomonServer.Tools;

namespace PomomonServer.Network
{
    /// <summary>
    /// Service responsible for handling the initial WebSocket handshake protocol.
    /// It manages the transition from a raw WebSocket connection to an authenticated <see cref="ConnectedClient"/>.
    /// </summary>
    public class ConnectionHandshakeService
    {
        private static readonly ILogger<ConnectionHandshakeService>? _logger =
            Log.ForContext<ConnectionHandshakeService>();

        private readonly SessionManager _sessionManager;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConnectionHandshakeService"/> class.
        /// </summary>
        /// <param name="sessionManager">The manager used to validate sessions and register clients.</param>
        public ConnectionHandshakeService(SessionManager sessionManager)
        {
            _sessionManager = sessionManager;
        }

        /// <summary>
        /// Orchestrates the handshake process for a newly established WebSocket.
        /// Routes the connection through either the Initial Connect path or the Reconnect path.
        /// </summary>
        /// <param name="socket">The raw WebSocket instance provided by the middleware.</param>
        /// <returns>A task representing the asynchronous handshake operation.</returns>
        public async Task HandleNewConnectionAsync(WebSocket socket)
        {
            _logger?.LogInformation("New WebSocket connection established.");
            var buffer = new byte[1024 * 4];

            try
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger?.LogInformation("WebSocket closed before handshake.");
                    return;
                }

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var (type, payload) = json.ParseMessage();

                _logger?.LogDebug("Handshake: Received {MessageType}: {Payload}", type, json);

                // =================================
                // PATH A: New player (HELLO_SERVER)
                // =================================
                if (type == MessageType.HELLO_SERVER)
                {
                    _logger?.LogInformation("Handshake: Processing HELLO_SERVER.");
                    var helloData = new HelloClientData
                    {
                        Sessions = await _sessionManager.GetAvailableSessionsAsync(),
                    };
                    await SendRawAsync(socket, helloData);

                    result = await socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        CancellationToken.None
                    );
                    json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    var (nextType, nextPayload) = json.ParseMessage();

                    _logger?.LogDebug(
                        "Handshake: Received {MessageType}: {Payload}",
                        nextType,
                        json
                    );

                    if (nextType == MessageType.CONNECT && nextPayload is ConnectData connectData)
                    {
                        await ProcessInitialConnectAsync(socket, connectData);
                    }
                    else
                    {
                        _logger?.LogWarning(
                            "Handshake: Unexpected message {MessageType} after HELLO_SERVER.",
                            nextType
                        );
                        await SendInvalidMessageAndCloseAsync(
                            socket,
                            json,
                            "Expected CONNECT after HELLO_SERVER."
                        );
                    }
                }
                // ==========================================
                // PATH B: Player is reconnecting (RECONNECT)
                // ==========================================
                else if (type == MessageType.RECONNECT && payload is ReconnectData reconnectData)
                {
                    _logger?.LogInformation(
                        $"Handshake: Processing RECONNECT for PlayerId {reconnectData.PlayerId}.",
                        reconnectData.PlayerId
                    );
                    await ProcessReconnectAsync(socket, reconnectData);
                }
                // ============================
                // ERROR: Invalid first message
                // ============================
                else
                {
                    _logger?.LogWarning("Handshake: Invalid first message {MessageType}.", type);
                    await SendErrorAndCloseAsync(
                        socket,
                        (ErrorCode.CLIENT_NOT_CONNECTED, "First message must be HELLO_SERVER or RECONNECT.")
                    );
                }
            }
            catch (JsonException ex)
            {
                _logger?.LogError(ex, "Handshake: Malformed JSON or protocol violation.");
                await SendInvalidMessageAndCloseAsync(
                    socket,
                    Encoding.UTF8.GetString(buffer),
                    "Malformed JSON during handshake."
                );
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Handshake: Unexpected error.");
                if (socket.State == WebSocketState.Open)
                {
                    await socket.CloseAsync(
                        WebSocketCloseStatus.InternalServerError,
                        "Handshake error",
                        CancellationToken.None
                    );
                }
            }
        }

        /// <summary> Processes the logic for a first-time connection to a specific session. </summary>
        private async Task ProcessInitialConnectAsync(WebSocket socket, ConnectData connectData)
        {
            if (!_sessionManager.SessionExists(connectData.SessionId))
            {
                await SendErrorAndCloseAsync(
                    socket,
                    (ErrorCode.SESSION_DOESNT_EXIST, "Session not found.")
                );
                return;
            }

            var playerId = Guid.NewGuid();
            var reconnectToken = Guid.NewGuid();

            var client = new ConnectedClient(
                playerId,
                connectData.SessionId,
                connectData.Name,
                connectData.Role,
                socket,
                _sessionManager,
                handshakeCompleted: false
            );

            var error = await _sessionManager.TryJoinSessionAsync(client, reconnectToken);
            if (error == null)
            {
                var connectedData = new ConnectedData
                {
                    PlayerId = playerId,
                    ReconnectToken = reconnectToken,
                };
                await SendRawAsync(socket, connectedData);
                await client.CompleteHandshakeAsync();

                _logger?.LogInformation(
                    $"Handshake: Player {client.Name} successfully connected as {client.Role}.",
                    client.Name
                );

                await client.ListenAsync();
            }
            else
            {
                await SendErrorAndCloseAsync(socket, (error.Value, null));
                return;
            }
        }

        /// <summary> Processes the logic for restoring a session after a disconnection. </summary>
        private async Task ProcessReconnectAsync(WebSocket socket, ReconnectData reconnectData)
        {
            var (existingPlayerInfo, error) = _sessionManager.ValidateReconnect(reconnectData);

            if (error != null)
            {
                await SendErrorAndCloseAsync(socket, (error.Value, null));
                return;
            }

            if (existingPlayerInfo == null)
            {
                // Should not happen if error is null, but for safety:
                await SendErrorAndCloseAsync(
                    socket,
                    (ErrorCode.RECONNECT_TOKEN_DOESNT_EXIST, "Internal validation error.")
                );
                return;
            }

            if (_sessionManager.IsKicked(reconnectData.PlayerId))
            {
                await SendErrorAndCloseAsync(
                    socket,
                    (ErrorCode.KICKED, "You have been kicked from this session.")
                );
                return;
            }

            var client = new ConnectedClient(
                reconnectData.PlayerId,
                reconnectData.SessionId,
                existingPlayerInfo.Name,
                existingPlayerInfo.Role,
                socket,
                _sessionManager,
                handshakeCompleted: false
            )
            {
                SelectedCharacter = existingPlayerInfo.SelectedCharacter
            };

            if (await _sessionManager.TryReconnectAsync(client, reconnectData.ReconnectToken))
            {
                var connectedData = new ConnectedData
                {
                    PlayerId = reconnectData.PlayerId,
                    ReconnectToken = reconnectData.ReconnectToken,
                };
                await SendRawAsync(socket, connectedData);
                await client.CompleteHandshakeAsync();

                await client.ListenAsync();
            }
            else
            {
                await SendErrorAndCloseAsync(
                    socket,
                    (
                        ErrorCode.SESSION_DOESNT_EXIST,
                        "Could not reconnect to the specified session."
                    )
                );
            }
        }

        /// <summary> Sends a raw JSON protocol message to the socket before the <see cref="ConnectedClient"/> is fully established. </summary>
        private async Task SendRawAsync<T>(WebSocket socket, T payload)
        {
            var json = payload.ToMessage().ToJson();
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }

        /// <summary> Sends an ERROR protocol message and immediately initiates a graceful WebSocket closure. </summary>
        private async Task SendErrorAndCloseAsync(WebSocket socket, (ErrorCode, string?) error)
        {
            error.Item2 ??= error.Item1.DefaultReason();

            await SendRawAsync(
                socket,
                new ErrorData() { Code = error.Item1, Reason = error.Item2 }
            );

            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Handshake failed",
                CancellationToken.None
            );
        }

        /// <summary> Sends an INVALID_MESSAGE protocol message and immediately initiates a graceful WebSocket closure. </summary>
        private async Task SendInvalidMessageAndCloseAsync(
            WebSocket socket,
            string invalidMessage,
            string? reason = null
        )
        {
            await SendRawAsync(socket, new InvalidMessageData() { InvalidMessage = invalidMessage });

            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                reason ?? "Handshake failed due to invalid message",
                CancellationToken.None
            );
        }
    }
}
