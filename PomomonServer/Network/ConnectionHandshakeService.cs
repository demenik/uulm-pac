using System.Net.WebSockets;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using PomomonServer.Models;

namespace PomomonServer.Network
{
    /// <summary>
    /// Service responsible for handling the initial WebSocket handshake protocol.
    /// It manages the transition from a raw WebSocket connection to an authenticated <see cref="ConnectedClient"/>.
    /// </summary>
    public class ConnectionHandshakeService
    {
        private readonly SessionManager _sessionManager;

        /// <summary>
        /// Global JSON serialization options for outgoing handshake messages.
        /// Uses relaxed escaping to ensure human-readable JSON in logs/network and string-based Enums.
        /// </summary>
        private static readonly JsonSerializerOptions SendOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() },
        };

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
            var buffer = new byte[1024 * 4];

            try
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );
                if (result.MessageType == WebSocketMessageType.Close)
                    return;

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var (type, payload) = json.ParseMessage();

                // =================================
                // PATH A: New player (HELLO_SERVER)
                // =================================
                if (type == MessageType.HELLO_SERVER)
                {
                    var helloData = new HelloClientData
                    {
                        Sessions = _sessionManager.GetAvailableSessions(),
                    };
                    await SendRawAsync(socket, helloData);

                    result = await socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        CancellationToken.None
                    );
                    json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    var (nextType, nextPayload) = json.ParseMessage();

                    if (nextType == MessageType.CONNECT && nextPayload is ConnectData connectData)
                    {
                        await ProcessInitialConnectAsync(socket, connectData);
                    }
                    else
                    {
                        await SendErrorAndCloseAsync(
                            socket,
                            ErrorCode.FORBIDDEN_PHASE_ACTION,
                            "Expected CONNECT after HELLO_CLIENT."
                        );
                    }
                }
                // ==========================================
                // PATH B: Player is reconnecting (RECONNECT)
                // ==========================================
                else if (type == MessageType.RECONNECT && payload is ReconnectData reconnectData)
                {
                    await ProcessReconnectAsync(socket, reconnectData);
                }
                // ============================
                // ERROR: Invalid first message
                // ============================
                else
                {
                    await SendErrorAndCloseAsync(
                        socket,
                        ErrorCode.FORBIDDEN_PHASE_ACTION,
                        "First message must be HELLO_SERVER or RECONNECT."
                    );
                }
            }
            catch (JsonException)
            {
                await SendErrorAndCloseAsync(
                    socket,
                    ErrorCode.INVALID_ENUM,
                    "Malformed JSON during handshake."
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Handshake failed: {ex.Message}");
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
                    ErrorCode.SESSION_DOESNT_EXIST,
                    "Session not found."
                );
                return;
            }

            var playerId = Guid.NewGuid();
            var reconnectToken = Guid.NewGuid();

            var connectedData = new ConnectedData
            {
                PlayerId = playerId,
                ReconnectToken = reconnectToken,
            };
            await SendRawAsync(socket, connectedData);

            var client = new ConnectedClient(
                playerId,
                connectData.SessionId,
                connectData.Name,
                connectData.Role,
                socket
            );

            if (await _sessionManager.TryJoinSessionAsync(client, reconnectToken))
            {
                await client.ListenAsync();
            }
            else
            {
                await SendErrorAndCloseAsync(
                    socket,
                    ErrorCode.MAX_PLAYER_COUNT_REACHED,
                    "Session is full."
                );
                return;
            }
        }

        /// <summary> Processes the logic for restoring a session after a disconnection. </summary>
        private async Task ProcessReconnectAsync(WebSocket socket, ReconnectData reconnectData)
        {
            var existingPlayerInfo = _sessionManager.ValidateReconnect(reconnectData);

            if (existingPlayerInfo == null)
            {
                await SendErrorAndCloseAsync(
                    socket,
                    ErrorCode.RECONNECT_TOKEN_DOESNT_EXIST,
                    "Invalid reconnect data or token expired."
                );
                return;
            }

            var connectedData = new ConnectedData
            {
                PlayerId = reconnectData.PlayerId,
                ReconnectToken = reconnectData.ReconnectToken,
            };
            await SendRawAsync(socket, connectedData);

            var client = new ConnectedClient(
                reconnectData.PlayerId,
                reconnectData.SessionId,
                existingPlayerInfo.Name,
                existingPlayerInfo.Role,
                socket
            );

            if (await _sessionManager.TryReconnectAsync(client, reconnectData.ReconnectToken))
            {
                await client.ListenAsync();
            }
            else
            {
                await SendErrorAndCloseAsync(
                    socket,
                    ErrorCode.SESSION_DOESNT_EXIST,
                    "Could not reconnect to the specified session."
                );
            }
        }

        /// <summary> Sends a raw JSON protocol message to the socket before the <see cref="ConnectedClient"/> is fully established. </summary>
        private async Task SendRawAsync<T>(WebSocket socket, T payload)
        {
            var json = JsonSerializer.Serialize(payload.ToMessage());
            var bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }

        /// <summary> Sends an ERROR protocol message and immediately initiates a graceful WebSocket closure. </summary>
        private async Task SendErrorAndCloseAsync(WebSocket socket, ErrorCode code, string reason)
        {
            var error = new ErrorData { Code = code, Reason = reason };
            await SendRawAsync(socket, error);
            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Handshake failed",
                CancellationToken.None
            );
        }
    }
}
