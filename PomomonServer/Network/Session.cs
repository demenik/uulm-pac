using System.Collections.Concurrent;
using PomomonServer.Ingame;
using PomomonServer.Lobby;
using PomomonServer.Models;

namespace PomomonServer.Network
{
    /// <summary>
    /// Represents a single game session (lobby or active match).
    /// Manages the collection of connected clients and provides hooks for game logic to react to lifecycle events.
    /// </summary>
    public class Session
    {
        /// <summary> Gets the unique identifier for this session. </summary>
        public Guid Id { get; }

        /// <summary> Gets or sets a value indicating whether the game match has already started. </summary>
        public bool IsGameRunning { get; set; } = false;

        /// <summary>
        /// Gets the maximum number of messages a client is allowed to send per second.
        /// Used for rate-limiting to prevent server exhaustion or spamming.
        /// </summary>
        public int MessageLimitPerSecond;

        /// <summary>
        /// Gets the configuration for the current match.
        /// Initialized via constructor but can be replaced internally if needed.
        /// </summary>
        public MatchConfig MatchConfig;

        /// <summary>
        /// Gets the board layout. Set internally during session initialization.
        /// </summary>
        public BoardConfig BoardConfig;

        /// <summary> Gets the unique identifier of the associated chatroom. </summary>
        public Guid ChatRoomId { get; set; }

        /// <summary> Gets the URL of the chat server. </summary>
        public string ChatUrl { get; set; } = string.Empty;

        /// <summary> Returns the number of players in this session. </summary>
        public int ConnectedPlayersCount =>
            _players.Values.Count(player => player.Role is PlayerRole.PLAYER or PlayerRole.AI);

        /// <summary> Thread-safe dictionary storing all currently associated players, keyed by their unique PlayerId. </summary>
        private readonly ConcurrentDictionary<Guid, ConnectedClient> _players = new();

        /// <summary> Occurs when a new player successfully joins the session for the first time. </summary>
        public event Func<ConnectedClient, Task>? OnPlayerJoined;

        /// <summary> Occurs when an existing player reconnects to the session after a connection loss. </summary>
        public event Func<ConnectedClient, Task>? OnPlayerReconnected;

        /// <summary> Occurs when the game match officially starts. </summary>
        public event Func<Task>? OnGameStarted;

        /// <summary>
        /// Marks the game as running and triggers the <see cref="OnGameStarted"/> event.
        /// </summary>
        public async Task StartGame()
        {
            IsGameRunning = true;
            if (OnGameStarted != null)
            {
                var tasks = OnGameStarted.GetInvocationList().Cast<Func<Task>>().Select(h => h());
                await Task.WhenAll(tasks);
            }
        }

        /// <summary> Occurs when any connected player sends a message. </summary>
        public event MessageRecievedHandler? OnPlayerMessage;
        private readonly ConcurrentDictionary<Guid, MessageRecievedHandler> _clientMessageHandlers =
            new();

        /// <summary> Occurs when a player is removed from the session. </summary>
        public event Func<Guid, Task>? OnPlayerLeft;

        /// <summary>
        /// Initializes a new instance of the <see cref="Session"/> class.
        /// </summary>
        /// <param name="id">The unique ID assigned to this session.</param>
        /// <param name="matchConfig">The Match-Config to be used for this session.</param>
        /// <param name="boardConfig">The Board-Config to be used for this session.</param>
        /// <param name="messageLimitPerSecond">The maximum amount of messages per second that clients can send.</param>
        public Session(
            Guid id,
            MatchConfig matchConfig,
            BoardConfig boardConfig,
            int messageLimitPerSecond
        )
        {
            Id = id;
            MatchConfig = matchConfig;
            BoardConfig = boardConfig;
            MessageLimitPerSecond = messageLimitPerSecond;

            new LobbyClass(this);
            new IngameClass(this);
        }

        /// <summary> Gets a read-only collection of all clients currently connected to this session. </summary>
        public IReadOnlyCollection<ConnectedClient> Players => _players.Values.ToList();

        /// <summary>
        /// Adds a player to the session and triggers the <see cref="OnPlayerJoined"/> event.
        /// </summary>
        /// <param name="client">The connected client representing the player.</param>
        /// <returns>
        /// <c>null</c> if the player was successfully added;
        /// otherwise an <see cref="ErrorCode"/> describing the failure.
        /// </returns>
        public async Task<ErrorCode?> AddPlayerAsync(ConnectedClient client)
        {
            if (IsGameRunning && (client.Role is PlayerRole.PLAYER or PlayerRole.AI))
                return ErrorCode.GAME_ALREADY_RUNNING;

            if (
                (client.Role is PlayerRole.PLAYER or PlayerRole.AI)
                && ConnectedPlayersCount >= BoardConfig.MaxPlayers
            )
                return ErrorCode.MAX_PLAYER_COUNT_REACHED;

            if (
                _players.Values.Any(p =>
                    p.Name.Equals(client.Name, StringComparison.OrdinalIgnoreCase)
                )
            )
                return ErrorCode.NAME_ALREADY_TAKEN;

            if (_players.TryAdd(client.PlayerId, client))
            {
                MessageRecievedHandler handler = async (ConnectedClient client, object payload) =>
                {
                    if (OnPlayerMessage != null)
                    {
                        var tasks = OnPlayerMessage
                            .GetInvocationList()
                            .Cast<MessageRecievedHandler>()
                            .Select(h => h(client, payload));
                        await Task.WhenAll(tasks);
                    }
                };
                _clientMessageHandlers.TryAdd(client.PlayerId, handler);
                client.OnMessageReceived += handler;

                if (OnPlayerJoined != null)
                {
                    var tasks = OnPlayerJoined
                        .GetInvocationList()
                        .Cast<Func<ConnectedClient, Task>>()
                        .Select(h => h(client));
                    await Task.WhenAll(tasks);
                }
                return null;
            }
            return ErrorCode.ALREADY_CONNECTED;
        }

        /// <summary>
        /// Replaces an existing player's client with a new connection and triggers the <see cref="OnPlayerReconnected"/> event.
        /// </summary>
        /// <param name="client">The new connected client instance for the reconnecting player.</param>
        /// <returns>
        /// <c>true</c> if the player was found and updated;
        /// <c>false</c> if the player was not previously part of this session.
        /// </returns>
        public async Task<bool> ReconnectPlayerAsync(ConnectedClient client)
        {
            if (_players.TryGetValue(client.PlayerId, out var oldClient))
            {
                if (_clientMessageHandlers.TryRemove(client.PlayerId, out var oldHandler))
                {
                    oldClient.OnMessageReceived -= oldHandler;
                }
                MessageRecievedHandler newHandler = async (
                    ConnectedClient client,
                    object payload
                ) =>
                {
                    if (OnPlayerMessage != null)
                    {
                        var tasks = OnPlayerMessage
                            .GetInvocationList()
                            .Cast<MessageRecievedHandler>()
                            .Select(h => h(client, payload));
                        await Task.WhenAll(tasks);
                    }
                };
                _clientMessageHandlers.TryAdd(client.PlayerId, newHandler);
                client.OnMessageReceived += newHandler;

                _players[client.PlayerId] = client;

                if (OnPlayerReconnected != null)
                {
                    var tasks = OnPlayerReconnected
                        .GetInvocationList()
                        .Cast<Func<ConnectedClient, Task>>()
                        .Select(h => h(client));
                    await Task.WhenAll(tasks);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Removes a player from the session by their ID and triggers the <see cref="OnPlayerLeft"/> event.
        /// </summary>
        /// <param name="playerId">The unique ID of the player to remove.</param>
        /// <returns>A task representing the asynchronous removal operation.</returns>
        public async Task RemovePlayerAsync(Guid playerId)
        {
            if (_players.TryRemove(playerId, out var client))
            {
                if (_clientMessageHandlers.TryRemove(client.PlayerId, out var oldHandler))
                {
                    client.OnMessageReceived -= oldHandler;
                }

                if (OnPlayerLeft != null)
                {
                    var tasks = OnPlayerLeft
                        .GetInvocationList()
                        .Cast<Func<Guid, Task>>()
                        .Select(h => h(playerId));
                    await Task.WhenAll(tasks);
                }
                await Task.FromResult(true);
            }
        }

        /// <summary>
        /// Sends a strongly-typed message payload to all currently connected clients in the session.
        /// </summary>
        /// <typeparam name="T">Used for taking in Data-Classes</typeparam>
        public virtual async Task BroadcastMessage<T>(T payload)
        {
            var sendTasks = _players.Values.Select(async player =>
            {
                try
                {
                    await player.SendAsync(payload);
                }
                catch
                {
                    /* Ignore */
                }
            });
            await Task.WhenAll(sendTasks);
        }
    }
}
