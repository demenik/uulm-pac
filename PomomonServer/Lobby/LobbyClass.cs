using System.Collections.Concurrent;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Lobby;

/// <summary>
/// Represents the lobby state and behavior for a session. The lobby is responsible for
/// the logic behind each lobby.
/// </summary>
public class LobbyClass
{
    private static readonly ILogger<LobbyClass>? _logger =
        PomomonServer.Tools.Log.ForContext<LobbyClass>();

    private readonly Session _session;
    private readonly ConcurrentDictionary<Guid, LobbyPlayer> _lobbyPlayers = new();
    private CancellationTokenSource? _timerCts;
    private long _timerStart;

    private readonly Random _random = new();
    private readonly SemaphoreSlim _startLock = new(1, 1);

    private IEnumerable<LobbyPlayer> Participants =>
        _lobbyPlayers.Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI);

    /// <summary>
    /// Initializes a new instance of the <see cref="LobbyClass"/> class and sets up event handlers for player join, leave, and reconnect events.
    /// </summary>
    public LobbyClass(Session session)
    {
        _session = session;
    }

    /// <summary>
    /// Handles the logic when a new player joins the lobby.
    /// </summary>
    /// <param name="client">The connected client representing the player.</param>
    public async Task HandlePlayerJoined(ConnectedClient client)
    {
        _logger?.LogInformation(
            "Player {PlayerName} ({PlayerId}) joined the lobby of Session {SessionId}.",
            client.Name,
            client.PlayerId,
            _session.Id
        );

        _lobbyPlayers.TryAdd(client.PlayerId, new LobbyPlayer(client));

        if (client.Role is PlayerRole.PLAYER or PlayerRole.AI)
            ResetTimer();

        await BroadcastLobbyStateAsync();
    }

    /// <summary>
    /// Handles the logic when a player leaves the lobby.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player who left.</param>
    public async Task HandlePlayerLeft(Guid playerId)
    {
        if (_lobbyPlayers.TryRemove(playerId, out var player))
        {
            _logger?.LogInformation(
                "Player {PlayerName} ({PlayerId}) left the lobby of Session {SessionId}.",
                player.Client.Name,
                playerId,
                _session.Id
            );

            if (player.Client.Role is PlayerRole.PLAYER or PlayerRole.AI)
                ResetTimer();
        }

        await BroadcastLobbyStateAsync();
    }

    /// <summary>
    /// Handles the logic when a player reconnects to the lobby.
    /// </summary>
    /// <param name="client">The connected client representing the reconnected player.</param>
    public async Task HandlePlayerReconnected(ConnectedClient client)
    {
        _logger?.LogInformation(
            "Player {PlayerName} ({PlayerId}) reconnected to the lobby of Session {SessionId}.",
            client.Name,
            client.PlayerId,
            _session.Id
        );

        if (_lobbyPlayers.TryGetValue(client.PlayerId, out var lobbyPlayer))
            lobbyPlayer.ReconnectClient(client);
        else
        {
            _lobbyPlayers.TryAdd(client.PlayerId, new LobbyPlayer(client));

            if (client.Role is PlayerRole.PLAYER or PlayerRole.AI)
                ResetTimer();
        }

        await BroadcastLobbyStateAsync();
    }

    private void ResetTimer()
    {
        _timerCts?.Cancel();
        _timerCts = null;
        _timerStart = 0;

        if (Participants.Count() >= 2)
        {
            StartTimer();
        }
    }

    private void StartTimer()
    {
        _timerCts = new CancellationTokenSource();
        _timerStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var token = _timerCts.Token;

        Task.Run(
            async () =>
            {
                try
                {
                    await Task.Delay(_session.MatchConfig.Durations.Lobby, token);
                    await OnTimerExpired();
                }
                catch (OperationCanceledException)
                {
                    // Timer was reset or cancelled
                }
            },
            token
        );
    }

    private async Task OnTimerExpired()
    {
        if (_session.IsGameRunning)
            return;

        var availableChars = Enum.GetValues<CharacterType>()
            .Where(c =>
                c != CharacterType.NONE && !_lobbyPlayers.Values.Any(p => p.Client.SelectedCharacter == c)
            )
            .ToList();

        foreach (var player in Participants)
        {
            player.IsReady = true;

            if (player.Client.SelectedCharacter == CharacterType.NONE && availableChars.Count > 0)
            {
                var charIndex = _random.Next(availableChars.Count);
                player.Client.SelectedCharacter = availableChars[charIndex];
                availableChars.RemoveAt(charIndex);
            }
        }
        await BroadcastLobbyStateAsync();

        await StartGameIfPossible();
    }

    private async Task StartGameIfPossible()
    {
        await _startLock.WaitAsync();
        try
        {
            if (_session.IsGameRunning)
                return;

            if (Participants.Count(p => p.IsReady) >= 2)
            {
                _logger?.LogInformation("Starting game for Session {SessionId}.", _session.Id);

                _timerCts?.Cancel();
                _timerCts = null;
                _timerStart = 0;

                await _session.BroadcastMessage(new GameStartData());
                await _session.StartGame();
            }
            else
            {
                await BroadcastLobbyStateAsync();
            }
        }
        finally
        {
            _startLock.Release();
        }
    }

    /// <summary>
    /// Gives the lobby the ability to broadcast the current lobby state to all connected clients whenever a player joins, leaves,
    /// or reconnects through events.
    /// </summary>
    private async Task BroadcastLobbyStateAsync()
    {
        var lobbyState = new PlayerInfoData
        {
            TimerStart = _timerStart,
            SessionId = _session.Id,
            MaxPlayers = _session.BoardConfig.MaxPlayers,
            RoomId = _session.ChatRoomId,
            ChatUrl = _session.ChatUrl,
            Players = Participants
                .Select(p => new PlayerEntry
                {
                    PlayerId = p.Client.PlayerId,
                    Name = p.Client.Name,
                    Role = p.Client.Role,
                    Character = p.Client.SelectedCharacter,
                    Ready = p.IsReady,
                })
                .ToList(),
            Spectators = _lobbyPlayers
                .Values.Where(p => p.Client.Role == PlayerRole.SPECTATOR)
                .Select(p => p.Client.Name)
                .ToList(),
            GameRunning = _session.IsGameRunning,
        };

        await _session.BroadcastMessage(lobbyState);
    }

    /// <summary>
    /// Processes a message sent by a player while in the lobby.
    /// </summary>
    /// <param name="client">The client that sent the message.</param>
    /// <param name="payload">The message payload.</param>
    public async Task PlayerSentMessage(ConnectedClient client, object payload)
    {
        if (_session.IsGameRunning)
            return;

        if (payload is PauseRequestData)
        {
            throw new ProtocolViolationException(ErrorCode.CANT_PAUSE_IN_LOBBY);
        }

        if (!_lobbyPlayers.TryGetValue(client.PlayerId, out var lobbyPlayer))
            return;

        switch (payload)
        {
            case CharacterChosenData data:
                await HandleCharacterChosen(lobbyPlayer, data);
                break;
            case ReadyData data:
                await HandleReady(lobbyPlayer, data);
                break;
            case LeaveSessionData data:
                await HandleLeaveSession(lobbyPlayer, data);
                break;
            default:
                throw new ProtocolViolationException(
                    ErrorCode.FORBIDDEN_PHASE_ACTION,
                    "This message is not allowed in the Lobby phase."
                );
        }
    }

    private async Task HandleCharacterChosen(LobbyPlayer player, CharacterChosenData data)
    {
        if (player.Client.Role == PlayerRole.SPECTATOR)
        {
            throw new ProtocolViolationException(ErrorCode.SPECTATORS_CANT_PICK_CHARACTERS);
        }

        if (player.IsReady)
        {
            throw new ProtocolViolationException(ErrorCode.PLAYER_ALREADY_READY);
        }

        if (data.Character != CharacterType.NONE)
        {
            if (player.Client.SelectedCharacter == data.Character)
            {
                await player.Client.SendErrorAsync(ErrorCode.SELECTED_SAME_CHARACTER, null);
                return;
            }

            bool alreadyTaken = Participants.Any(p =>
                p.Client.PlayerId != player.Client.PlayerId && p.Client.SelectedCharacter == data.Character
            );
            if (alreadyTaken)
            {
                await player.Client.SendErrorAsync(ErrorCode.CHARACTER_NOT_AVAILABLE, null);
                return;
            }
        }

        player.Client.SelectedCharacter = data.Character;
        player.Client.SessionManager.UpdatePlayerCharacter(player.Client.PlayerId, data.Character);
        await BroadcastLobbyStateAsync();
    }

    private async Task HandleReady(LobbyPlayer player, ReadyData data)
    {
        if (player.Client.Role == PlayerRole.SPECTATOR)
            throw new ProtocolViolationException(ErrorCode.SPECTATOR_IS_NEVER_READY);

        if (data.Ready && player.Client.SelectedCharacter == CharacterType.NONE)
        {
            throw new ProtocolViolationException(
                ErrorCode.FORBIDDEN_PHASE_ACTION, // NOTE: This might not be the correct error code
                "You must select a character before you can be ready."
            );
        }

        player.IsReady = data.Ready;
        await BroadcastLobbyStateAsync();

        if (Participants.All(p => p.IsReady))
            await StartGameIfPossible();
    }

    private async Task HandleLeaveSession(LobbyPlayer player, LeaveSessionData data)
    {
        await player.Client.SendHelloClientAsync();
        await player.Client.LeaveSessionAsync();
        await _session.RemovePlayerAsync(player.Client.PlayerId);
    }
}
