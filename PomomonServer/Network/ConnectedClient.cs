using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonShared.Models;
using PomomonServer.Tools;

namespace PomomonServer.Network
{
    /// <summary>
    /// Represents a delegate for handling received messages from a connected client.
    /// </summary>
    /// <param name="client">The client that sent the message.</param>
    /// <param name="payload">The deserialized data object.</param>
    public delegate Task MessageRecievedHandler(ConnectedClient client, object payload);

    /// <summary>
    /// Represents a delegate for handling client disconnection events.
    /// </summary>
    /// <param name="client">The client that has disconnected.</param>
    public delegate Task ClientDisconnectedHandler(ConnectedClient client);

    /// <summary>
    /// Represents a connected client and handles its WebSocket communication with the server.
    /// This class acts as the bridge between the physical network socket and the logical game player.
    /// </summary>
    public class ConnectedClient
    {
        private static readonly ILogger<ConnectedClient>? _logger =
            Log.ForContext<ConnectedClient>();

        /// <summary> Gets the unique identifier of the session the client is currently associated with. </summary>
        public Guid SessionId { get; set; }

        /// <summary> Gets the unique identifier of the player. </summary>
        public Guid PlayerId { get; }

        /// <summary> Gets the name of the player. </summary>
        public string Name { get; }

        /// <summary> Gets the role assigned to this client (e.g., Player, Spectator, or AI). </summary>
        public PlayerRole Role { get; }

        /// <summary> Gets or sets the role assigned to this  </summary>
        public CharacterType SelectedCharacter { get; set; } = CharacterType.NONE;

        /// <summary> Occurs when a valid protocol message is received and successfully parsed. </summary>
        public event MessageRecievedHandler? OnMessageReceived;

        /// <summary> Occurs when the WebSocket connection is closed or lost. </summary>
        public event ClientDisconnectedHandler? OnDisconnected;

        /// <summary> The underlying WebSocket used for communication. </summary>
        private readonly WebSocket _socket;

        /// <summary> The session manager used to record protocol violations. </summary>
        private readonly SessionManager _sessionManager;

        /// <summary> Ensures that only one message is being sent at a time to maintain order and socket integrity. </summary>
        private readonly SemaphoreSlim _sendLock = new(1, 1);

        /// <summary> Flag indicating whether the initial connection handshake has been successfully completed. </summary>
        private bool _handshakeCompleted = false;

        /// <summary> Temporary buffer for messages received before the handshake is finished. </summary>
        private readonly ConcurrentQueue<object> _messageBuffer = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="ConnectedClient"/> class.
        /// </summary>
        /// <param name="playerId">The unique ID of the player.</param>
        /// <param name="sessionId">The ID of the session the player is joining.</param>
        /// <param name="name">The chosen name of the player.</param>
        /// <param name="role">The role of the client.</param>
        /// <param name="socket">The established WebSocket connection.</param>
        /// <param name="sessionManager">The manager used to record violations.</param>
        /// <param name="handshakeCompleted">Whether the handshake is already completed (default true for tests).</param>
        public ConnectedClient(
            Guid playerId,
            Guid sessionId,
            string name,
            PlayerRole role,
            WebSocket socket,
            SessionManager sessionManager,
            bool handshakeCompleted = true
        )
        {
            PlayerId = playerId;
            SessionId = sessionId;
            Name = name;
            Role = role;
            _socket = socket;
            _sessionManager = sessionManager;
            _handshakeCompleted = handshakeCompleted;

            OnMessageReceived += async (sender, payload) =>
            {
                if (SessionId == Guid.Empty)
                {
                    if (payload is HelloServerData)
                    {
                        await SendHelloClientAsync();
                    }
                    else if (payload is ConnectData connectData)
                    {
                        SessionId = connectData.SessionId;
                        SelectedCharacter = CharacterType.NONE;

                        var newReconnectToken = Guid.NewGuid();
                        var joinError = await _sessionManager.TryJoinSessionAsync(this, newReconnectToken);
                        if (joinError != null)
                        {
                            SessionId = Guid.Empty;
                            await SendErrorAsync(joinError.Value, "Could not join new session.");
                        }
                        else
                        {
                            var newConnectedData = new ConnectedData
                            {
                                PlayerId = PlayerId,
                                ReconnectToken = newReconnectToken,
                            };
                            await SendAsync(newConnectedData);
                        }
                    }
                }
            };
        }


        /// <summary>
        /// Marks the handshake as complete and flushes any buffered messages.
        /// </summary>
        public async Task CompleteHandshakeAsync()
        {
            _handshakeCompleted = true;

            while (_messageBuffer.TryDequeue(out var payload))
            {
                await SendAsync(payload);
            }
        }

        /// <summary>
        /// Sends a strongly-typed payload to the client by wrapping it in a protocol message.
        /// If the handshake is not yet complete, the message is buffered.
        /// </summary>
        /// <typeparam name="T">The type of the data payload.</typeparam>
        /// <param name="payload">The data object to be sent.</param>
        /// <returns>A task that represents the asynchronous send operation.</returns>
        public async Task SendAsync<T>(T payload)
        {
            if (payload == null)
                return;

            if (!_handshakeCompleted)
            {
                _messageBuffer.Enqueue(payload);
                return;
            }

            await _sendLock.WaitAsync();
            try
            {
                if (_socket.State == WebSocketState.Open)
                {
                    var message = payload.ToMessage();
                    var json = message.ToJson();

                    _logger?.LogDebug(
                        "Sending {MessageType} to {PlayerName} ({PlayerId}): {Payload}",
                        message.Type,
                        Name,
                        PlayerId,
                        Log.TrimPayload(json)
                    );

                    var buffer = Encoding.UTF8.GetBytes(json);

                    await _socket.SendAsync(
                        new ArraySegment<byte>(buffer),
                        WebSocketMessageType.Text,
                        true,
                        CancellationToken.None
                    );
                }
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>
        /// Sends an error payload to the client.
        /// </summary>
        /// <param name="code">The error code to be sent.</param>
        /// <param name="reason">Optionally add a reason for this error code.
        /// If null, the default reason for this error code will be sent.</param>
        public async Task SendErrorAsync(ErrorCode code, String? reason)
        {
            _logger?.LogWarning(
                "Sending error {ErrorCode} to {PlayerName} ({PlayerId}): {Reason}",
                code,
                Name,
                PlayerId,
                reason ?? code.DefaultReason()
            );

            await this.SendAsync(
                new ErrorData { Code = code, Reason = reason ?? code.DefaultReason() }
            );
        }

        /// <summary>
        /// Gracefully closes the WebSocket connection with the specified reason.
        /// </summary>
        /// <param name="reason">The reason for the disconnection.</param>
        /// <returns>A task that represents the asynchronous disconnect operation.</returns>
        public async Task DisconnectAsync(string reason)
        {
            _logger?.LogInformation(
                "Closing connection for {PlayerName} ({PlayerId}): {Reason}",
                Name,
                PlayerId,
                reason
            );

            if (_socket.State == WebSocketState.Open)
            {
                await _socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    reason,
                    CancellationToken.None
                );
            }
        }

        /// <summary>
        /// Starts the continuous loop to listen for incoming WebSocket messages.
        /// Parses incoming JSON strings and triggers the <see cref="OnMessageReceived"/> event.
        /// </summary>
        /// <returns>A task that represents the listening loop.</returns>
        public async Task ListenAsync()
        {
            using var scope = _logger?.BeginScope(
                new Dictionary<string, object>
                {
                    ["SessionId"] = SessionId,
                    ["PlayerId"] = PlayerId,
                    ["PlayerName"] = Name,
                }
            );

            var buffer = new byte[1024 * 4];
            try
            {
                while (_socket.State == WebSocketState.Open)
                {
                    using var ms = new MemoryStream();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await _socket.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            CancellationToken.None
                        );
                        if (result.MessageType == WebSocketMessageType.Close)
                            break;

                        ms.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Close)
                        break;

                    var json = Encoding.UTF8.GetString(ms.ToArray());

                    // Track the current message for automatic exception handling
                    ProtocolContext.CurrentRawMessage.Value = json;

                    try
                    {
                        var (type, payload) = json.ParseMessage();

                        _logger?.LogDebug(
                            "Received {MessageType} from {PlayerName} ({PlayerId}): {Payload}",
                            type,
                            Name,
                            PlayerId,
                            Log.TrimPayload(json)
                        );

                        if (OnMessageReceived != null)
                        {
                            var tasks = OnMessageReceived
                                .GetInvocationList()
                                .Cast<MessageRecievedHandler>()
                                .Select(h => h(this, payload));
                            await Task.WhenAll(tasks);
                        }
                    }
                    catch (ProtocolViolationException ex)
                    {
                        await HandleViolationAsync(ex.ErrorCode, ex.Message);
                    }
                    catch (InvalidMessageException ex)
                    {
                        await HandleInvalidMessageAsync(ex.InvalidMessage);
                    }
                    catch (JsonException ex)
                    {
                        _logger?.LogError(
                            ex,
                            "Failed to parse message from {PlayerName} ({PlayerId}): {Payload}",
                            Name,
                            PlayerId,
                            Log.TrimPayload(json)
                        );

                        // If the exception message indicates an enum conversion failure, send INVALID_ENUM
                        if (
                            ex.Message.Contains("enum", StringComparison.OrdinalIgnoreCase)
                            || ex.Message.Contains("converter", StringComparison.OrdinalIgnoreCase)
                        )
                            await HandleViolationAsync(ErrorCode.INVALID_ENUM, ex.Message);
                        else
                            await HandleInvalidMessageAsync(json);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(
                            ex,
                            "Unexpected error processing message from {PlayerName} ({PlayerId}): {Payload}",
                            Name,
                            PlayerId,
                            Log.TrimPayload(json)
                        );
                    }
                    finally
                    {
                        ProtocolContext.CurrentRawMessage.Value = null;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(
                    ex,
                    "Fatal error in ListenAsync for {PlayerName} ({PlayerId}).",
                    Name,
                    PlayerId
                );
            }
            finally
            {
                if (OnDisconnected != null)
                {
                    var tasks = OnDisconnected
                        .GetInvocationList()
                        .Cast<ClientDisconnectedHandler>()
                        .Select(h => h(this));
                    await Task.WhenAll(tasks);
                }
            }
        }

        /// <summary>
        /// Records a protocol violation for this client.
        /// Sends the specified error first, then a KICKED message if the threshold is reached.
        /// </summary>
        /// <param name="code">The error code of the violation.</param>
        /// <param name="reason">An optional reason for the error.</param>
        public async Task RecordViolationAsync(ErrorCode code, string? reason)
        {
            await SendErrorAsync(code, reason);

            bool kicked = _sessionManager.RecordViolation(PlayerId);

            if (kicked)
            {
                await SendErrorAsync(ErrorCode.KICKED, null);
                await DisconnectAsync("Kicked for protocol violations.");
                await _sessionManager.LeaveSessionAsync(PlayerId);
            }
        }

        /// <summary>
        /// Handles a protocol violation by recording it and potentially kicking the client.
        /// </summary>
        private async Task HandleViolationAsync(ErrorCode code, string reason) => await RecordViolationAsync(code, reason);

        /// <summary>
        /// Handles an invalid message by recording it and potentially kicking the client.
        /// </summary>
        /// <param name="invalidMessage">The original faulty message string.</param>
        private async Task HandleInvalidMessageAsync(string invalidMessage)
        {
            await SendAsync(new InvalidMessageData { InvalidMessage = invalidMessage });

            bool kicked = _sessionManager.RecordViolation(PlayerId);

            if (kicked)
            {
                await SendErrorAsync(ErrorCode.KICKED, null);
                await DisconnectAsync("Kicked for protocol violations.");
                await _sessionManager.LeaveSessionAsync(PlayerId);
            }
        }

        /// <summary>
        /// Sends a HelloClient message to the client containing the list of available sessions.
        /// </summary>
        public async Task SendHelloClientAsync()
        {
            await SendAsync(new HelloClientData
            {
                Sessions = await _sessionManager.GetAvailableSessionsAsync(),
            });
        }

        /// <summary>
        /// Informs the session manager that this client is leaving the session, allowing it to clean up any associated state.
        /// </summary>
        public async Task LeaveSessionAsync()
        {
            SessionId = Guid.Empty;
            await SendHelloClientAsync();
            await _sessionManager.LeaveSessionAsync(PlayerId);
        }

        /// <summary> Gets the session manager associated with this client. </summary>
        public SessionManager SessionManager => _sessionManager;
    }
}
