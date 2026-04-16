using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonServer.Models;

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
        /// <summary> Gets the unique identifier of the session the client is currently associated with. </summary>
        public Guid SessionId { get; }

        /// <summary> Gets the unique identifier of the player. </summary>
        public Guid PlayerId { get; }

        /// <summary> Gets the name of the player. </summary>
        public string Name { get; }

        /// <summary> Gets the role assigned to this client (e.g., Player, Spectator, or AI). </summary>
        public PlayerRole Role { get; }

        /// <summary> Occurs when a valid protocol message is received and successfully parsed. </summary>
        public event MessageRecievedHandler? OnMessageReceived;

        /// <summary> Occurs when the WebSocket connection is closed or lost. </summary>
        public event ClientDisconnectedHandler? OnDisconnected;

        /// <summary> The underlying WebSocket used for communication. </summary>
        private readonly WebSocket _socket;

        /// <summary> The session manager used to record protocol violations. </summary>
        private readonly SessionManager _sessionManager;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConnectedClient"/> class.
        /// </summary>
        /// <param name="playerId">The unique ID of the player.</param>
        /// <param name="sessionId">The ID of the session the player is joining.</param>
        /// <param name="name">The chosen name of the player.</param>
        /// <param name="role">The role of the client.</param>
        /// <param name="socket">The established WebSocket connection.</param>
        /// <param name="sessionManager">The manager used to record violations.</param>
        public ConnectedClient(
            Guid playerId,
            Guid sessionId,
            string name,
            PlayerRole role,
            WebSocket socket,
            SessionManager sessionManager
        )
        {
            PlayerId = playerId;
            SessionId = sessionId;
            Name = name;
            Role = role;
            _socket = socket;
            _sessionManager = sessionManager;
        }

        /// <summary>
        /// Sends a strongly-typed payload to the client by wrapping it in a protocol message.
        /// </summary>
        /// <typeparam name="T">The type of the data payload.</typeparam>
        /// <param name="payload">The data object to be sent.</param>
        /// <returns>A task that represents the asynchronous send operation.</returns>
        public async Task SendAsync<T>(T payload)
        {
            if (_socket.State == WebSocketState.Open)
            {
                var message = payload.ToMessage();
                var json = message.ToJson();
                var buffer = Encoding.UTF8.GetBytes(json);

                await _socket.SendAsync(
                    new ArraySegment<byte>(buffer),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
        }

        /// <summary>
        /// Gracefully closes the WebSocket connection with the specified reason.
        /// </summary>
        /// <param name="reason">The reason for the disconnection.</param>
        /// <returns>A task that represents the asynchronous disconnect operation.</returns>
        public async Task DisconnectAsync(string reason)
        {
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
            var buffer = new byte[1024 * 4];
            try
            {
                while (_socket.State == WebSocketState.Open)
                {
                    var result = await _socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        CancellationToken.None
                    );
                    if (result.MessageType == WebSocketMessageType.Close)
                        break;

                    var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

                    try
                    {
                        var (type, payload) = json.ParseMessage();

                        if (OnMessageReceived != null)
                        {
                            await OnMessageReceived.Invoke(this, payload);
                        }
                    }
                    catch (ProtocolViolationException ex)
                    {
                        await HandleViolationAsync(ex.ErrorCode, ex.Message);
                    }
                    catch (JsonException)
                    {
                        await HandleViolationAsync(
                            ErrorCode.INVALID_ENUM,
                            "Malformed JSON or protocol violation."
                        );
                        await SendAsync(new InvalidMessageData { InvalidMessage = json });
                    }
                }
            }
            finally
            {
                if (OnDisconnected != null)
                {
                    await OnDisconnected.Invoke(this);
                }
            }
        }

        /// <summary>
        /// Handles a protocol violation by recording it and potentially kicking the client.
        /// </summary>
        private async Task HandleViolationAsync(ErrorCode code, string reason)
        {
            bool kicked = _sessionManager.RecordViolation(PlayerId);

            if (kicked)
            {
                await SendAsync(
                    new ErrorData
                    {
                        Code = ErrorCode.KICKED,
                        Reason = ErrorCode.KICKED.DefaultReason(),
                    }
                );
                await DisconnectAsync("Kicked for protocol violations.");
                await _sessionManager.LeaveSessionAsync(PlayerId);
            }
            else
            {
                await SendAsync(new ErrorData { Code = code, Reason = reason });
            }
        }
    }
}
