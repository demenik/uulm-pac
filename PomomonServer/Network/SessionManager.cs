using System.Collections.Concurrent;
using PomomonShared.Models;
using PomomonServer.Services;
using PomomonServer.Tools;

namespace PomomonServer.Network
{
    /// <summary>
    /// Represents essential player information required to restore a session state during reconnection.
    /// </summary>
    /// <param name="Name">The name of the player.</param>
    /// <param name="Role">The assigned role of the player.</param>
    /// <param name="SelectedCharacter">The selected character for the player.</param>
    /// <param name="ViolationCount">The number of protocol violations recorded for this player.</param>
    /// <param name="IsKicked">Indicates whether the player has been kicked from the session.</param>
    public record PlayerInfo(
        string Name,
        PlayerRole Role,
        CharacterType SelectedCharacter = CharacterType.NONE,
        int ViolationCount = 0,
        bool IsKicked = false
    );

    /// <summary>
    /// Manages all active game sessions and player-to-session mappings.
    /// Handles the logic for joining, leaving, and validating reconnections.
    /// </summary>
    public class SessionManager
    {
        private static readonly ILogger<SessionManager>? _logger = Log.ForContext<SessionManager>();

        /// <summary> Map of Player IDs to their current Session IDs to ensure a player is only in one session at a time. </summary>
        private readonly ConcurrentDictionary<Guid, Guid> _playerToSessionMap = new();

        /// <summary> Storage for reconnection tokens assigned to each player. </summary>
        private readonly ConcurrentDictionary<Guid, Guid> _reconnectTokens = new();

        /// <summary> Cache of player metadata used to reconstruct <see cref="ConnectedClient"/> objects upon reconnection. </summary>
        private readonly ConcurrentDictionary<Guid, PlayerInfo> _playerInfos = new();

        /// <summary> Collection of all active sessions currently running on the server. </summary>
        private readonly ConcurrentDictionary<Guid, Session> _sessions = new();

        private readonly ConfigService _configService;
        private readonly ChatService _chatService;

        /// <summary> Gets the maximum number of protocol violations allowed before a player is kicked. </summary>
        public int MaxProtocolViolations { get; }

        /// <summary> Initializes a new instance of the SessionManager and guarantees at least one open lobby. </summary>
        public SessionManager(
            ConfigService configService,
            ChatService chatService,
            IConfiguration configuration
        )
        {
            _configService = configService;
            _chatService = chatService;
            MaxProtocolViolations = configuration.GetValue<int>("MAX_PROTOCOL_VIOLATIONS", 3);

            Task.Run(async () => await EnsureOpenLobbyExistsAsync()).Wait();
        }

        /// <summary>
        /// Increments the violation count for a specific player and returns true if they should be kicked.
        /// </summary>
        /// <param name="playerId">The ID of the player.</param>
        /// <returns>True if the player has reached the violation threshold.</returns>
        public bool RecordViolation(Guid playerId)
        {
            if (_playerInfos.TryGetValue(playerId, out var info))
            {
                var newCount = info.ViolationCount + 1;
                var maxViolations = GetMaxViolations(playerId);
                var shouldKick = newCount >= maxViolations;

                _logger?.LogWarning(
                    "Player {PlayerName} ({PlayerId}) recorded violation {ViolationCount}/{MaxViolations}. Kick: {ShouldKick}",
                    info.Name,
                    playerId,
                    newCount,
                    maxViolations,
                    shouldKick
                );

                _playerInfos[playerId] = info with
                {
                    ViolationCount = newCount,
                    IsKicked = shouldKick,
                };
                return shouldKick;
            }
            return false;
        }

        private int GetMaxViolations(Guid playerId)
        {
            if (
                _playerToSessionMap.TryGetValue(playerId, out var sessionId)
                && _sessions.TryGetValue(sessionId, out var session)
            )
            {
                return session.MatchConfig.Match.MaxStrikes;
            }

            return MaxProtocolViolations;
        }

        /// <summary>
        /// Checks if a player has been kicked due to exceeding protocol violations.
        /// </summary>
        public bool IsKicked(Guid playerId)
        {
            return _playerInfos.TryGetValue(playerId, out var info) && info.IsKicked;
        }

        /// <summary>
        /// Checks if there is at least one open session in the lobby phase with available player slots.
        /// If not, a new session is automatically created using random configurations from the pool.
        /// </summary>
        private async Task EnsureOpenLobbyExistsAsync()
        {
            bool hasOpenLobby = _sessions.Values.Any(session =>
                !session.IsGameRunning
                && session.ConnectedPlayersCount < session.BoardConfig.MaxPlayers
            );

            if (!hasOpenLobby)
                await CreateSessionAsync();
        }

        /// <summary>
        /// Removes empty lobby sessions to prevent memory leaks,
        /// ensuring that at least one open lobby remains available.
        /// </summary>
        private async Task CleanupEmptyLobbiesAsync()
        {
            var emptyLobbies = _sessions
                .Values.Where(s => !s.IsGameRunning && s.ConnectedPlayersCount == 0)
                .ToList();

            int openLobbiesCount = _sessions.Values.Count(s =>
                !s.IsGameRunning && s.ConnectedPlayersCount < s.BoardConfig.MaxPlayers
            );

            foreach (var emptyLobby in emptyLobbies)
            {
                if (openLobbiesCount > 1)
                {
                    if (_sessions.TryRemove(emptyLobby.Id, out _))
                    {
                        if (emptyLobby.ChatRoomId != Guid.Empty)
                        {
                            // We don't need to wait for the chatroom to be deleted
                            _ = _chatService.DeleteChatroomAsync(emptyLobby.ChatRoomId);
                        }
                    }
                    openLobbiesCount--;
                }
            }

            await EnsureOpenLobbyExistsAsync();
        }

        /// <summary>
        /// Creates a new game session with configurations drawn from the configuration pool.
        /// </summary>
        /// <returns>The newly created Session object.</returns>
        private async Task<Session> CreateSessionAsync()
        {
            var sessionId = Guid.NewGuid();
            var configPair = _configService.GetRandomConfigPair();
            _logger?.LogInformation("Creating new session {SessionId}.", sessionId);

            var session = new Session(sessionId, configPair.Match, configPair.Board, 5);
            session.OnSessionEnded += OnSessionEnded;
            _sessions.TryAdd(sessionId, session);

            var chatroom = await _chatService.CreateChatroomAsync(sessionId.ToString());
            if (chatroom != null)
            {
                session.ChatRoomId = chatroom.Id;
                session.ChatUrl = _chatService.ChatUrl ?? string.Empty;
            }

            return session;
        }

        /// <summary>
        /// Retrieves a list of all currently available sessions and their metadata.
        /// This is used for the initial handshake to inform clients about joinable games.
        /// </summary>
        /// <returns>A list of <see cref="SessionInfo"/> objects containing session status.</returns>
        public async Task<List<SessionInfo>> GetAvailableSessionsAsync()
        {
            await CleanupEmptyLobbiesAsync();

            return _sessions
                .Values.Select(session => new SessionInfo
                {
                    SessionId = session.Id,
                    MaxPlayers = session.BoardConfig.MaxPlayers,
                    ConnectedPlayers = session.ConnectedPlayersCount,
                    GameRunning = session.IsGameRunning,
                    MessageLimitPerSecond = session.MessageLimitPerSecond,
                    GameConfig = session.MatchConfig,
                    BoardConfig = session.BoardConfig,
                })
                .ToList();
        }

        /// <summary>
        /// Synchronous version of <see cref="GetAvailableSessionsAsync"/> for backward compatibility.
        /// </summary>
        public List<SessionInfo> GetAvailableSessions()
        {
            return Task.Run(async () => await GetAvailableSessionsAsync()).Result;
        }

        /// <summary>
        /// Checks if a session with the specified ID exists.
        /// </summary>
        /// <param name="sessionId">The unique identifier of the session.</param>
        /// <returns><c>true</c> if the session exists; otherwise, <c>false</c>.</returns>
        public bool SessionExists(Guid sessionId) => _sessions.ContainsKey(sessionId);

        /// <summary>
        /// Attempts to add a new client to a session and registers their reconnection token.
        /// </summary>
        /// <param name="client">The connected client attempting to join.</param>
        /// <param name="reconnectToken">The token generated for this player's session.</param>
        /// <returns>
        /// <c>null</c> if the join was successful;
        /// otherwise an <see cref="ErrorCode"/> describing the failure.
        /// </returns>
        public async Task<ErrorCode?> TryJoinSessionAsync(ConnectedClient client, Guid reconnectToken)
        {
            // Player is already in session
            if (_playerToSessionMap.ContainsKey(client.PlayerId))
            {
                _logger?.LogWarning(
                    "Player {PlayerName} ({PlayerId}) attempted to join Session {SessionId} but is already in a session.",
                    client.Name,
                    client.PlayerId,
                    client.SessionId
                );

                return ErrorCode.ALREADY_CONNECTED;
            }

            // Kicked players cannot join new sessions
            if (IsKicked(client.PlayerId))
            {
                _logger?.LogWarning(
                    "Kicked player {PlayerName} ({PlayerId}) attempted to join Session {SessionId}.",
                    client.Name,
                    client.PlayerId,
                    client.SessionId
                );

                return ErrorCode.KICKED;
            }

            if (_sessions.TryGetValue(client.SessionId, out var session))
            {
                var error = await session.AddPlayerAsync(client);
                if (error == null)
                {
                    _logger?.LogInformation(
                        "Player {PlayerName} ({PlayerId}) successfully joined Session {SessionId}.",
                        client.Name,
                        client.PlayerId,
                        client.SessionId
                    );

                    _playerToSessionMap[client.PlayerId] = client.SessionId;
                    _reconnectTokens[client.PlayerId] = reconnectToken;

                    // Preserve existing PlayerInfo if it exists
                    if (!_playerInfos.TryGetValue(client.PlayerId, out var info))
                    {
                        info = new PlayerInfo(client.Name, client.Role);
                        _playerInfos[client.PlayerId] = info;
                    }
                    return null;
                }
                return error;
            }
            return ErrorCode.SESSION_DOESNT_EXIST;
        }

        /// <summary>
        /// Validates whether the provided reconnection data matches the stored player information and tokens.
        /// </summary>
        /// <param name="reconnectData">The data provided by the client attempting to reconnect.</param>
        /// <returns>
        /// A tuple containing:
        /// - info: The stored <see cref="PlayerInfo"/> if validation succeeds; otherwise, <c>null</c>.
        /// - error: An <see cref="ErrorCode"/> if validation fails; otherwise, <c>null</c>.
        /// </returns>
        public (PlayerInfo? info, ErrorCode? error) ValidateReconnect(ReconnectData reconnectData)
        {
            if (!_sessions.ContainsKey(reconnectData.SessionId))
                return (null, ErrorCode.SESSION_DOESNT_EXIST);

            if (!_playerInfos.TryGetValue(reconnectData.PlayerId, out var info))
                return (null, ErrorCode.PLAYER_DOESNT_EXIST);

            if (
                !_reconnectTokens.TryGetValue(reconnectData.PlayerId, out var expectedToken)
                || expectedToken != reconnectData.ReconnectToken
            )
                return (null, ErrorCode.RECONNECT_TOKEN_DOESNT_EXIST);

            return (info, null);
        }

        /// <summary>
        /// Attempts to restore a player's connection to their active session using a new client instance.
        /// </summary>
        /// <param name="client">The new client instance (with a new WebSocket) for the player.</param>
        /// <param name="reconnectToken">The token provided by the client for verification.</param>
        /// <returns>
        /// A task returning <c>true</c> if the reconnection was successful; otherwise, <c>false</c>.
        /// </returns>
        public async Task<bool> TryReconnectAsync(ConnectedClient client, Guid reconnectToken)
        {
            if (
                _reconnectTokens.TryGetValue(client.PlayerId, out var expectedToken)
                && expectedToken == reconnectToken
            )
            {
                if (_sessions.TryGetValue(client.SessionId, out var session))
                {
                    return await session.ReconnectPlayerAsync(client);
                }
            }
            return false;
        }

        /// <summary>
        /// Removes a player from their session and clears all associated reconnection data.
        /// </summary>
        /// <param name="playerId">The unique ID of the player leaving.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task LeaveSessionAsync(Guid playerId)
        {
            if (_playerToSessionMap.TryRemove(playerId, out var sessionId))
            {
                _logger?.LogInformation(
                    "Player {PlayerId} leaving Session {SessionId}.",
                    playerId,
                    sessionId
                );

                if (_sessions.TryGetValue(sessionId, out var session))
                {
                    if (session.Players.FirstOrDefault(p => p.PlayerId == playerId) is ConnectedClient client)
                    {
                        client.SessionId = Guid.Empty;
                    }
                    await session.RemovePlayerAsync(playerId);

                    if (session.Players.Count == 0)
                    {
                        _logger?.LogInformation("Session {SessionId} has no connected clients left. Deleting session.", sessionId);
                        await session.EndSessionAsync();
                    }
                }

                // If they were NOT kicked, we remove their token and player info
                if (!IsKicked(playerId))
                {
                    _reconnectTokens.TryRemove(playerId, out _);
                    _playerInfos.TryRemove(playerId, out _);
                }
                // If they WERE kicked, we keep the token and info so they can't reconnect using that token.

                await CleanupEmptyLobbiesAsync();
            }
        }

        private void OnSessionEnded(Session session)
        {
            _sessions.TryRemove(session.Id, out _);
            _ = CreateSessionAsync().Result;
        }

        /// <summary>
        /// Updates the stored SelectedCharacter for the given player to support reconnection.
        /// </summary>
        public void UpdatePlayerCharacter(Guid playerId, CharacterType character)
        {
            if (_playerInfos.TryGetValue(playerId, out var info))
            {
                _playerInfos[playerId] = info with { SelectedCharacter = character };
            }
        }
    }
}
