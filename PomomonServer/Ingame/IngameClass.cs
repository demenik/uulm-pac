using System.Collections.Concurrent;
using PomomonServer.Ingame.Phases;
using PomomonServer.Ingame.States;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Represents the ingame state and behavior for a session, orchestrating the transitions between game phases.
/// </summary>
public class IngameClass
{
    private static readonly ILogger<IngameClass>? _logger = PomomonServer.Tools.Log.ForContext<IngameClass>();

    private readonly Session _session;
    private readonly ConcurrentDictionary<Guid, IngamePlayer> _ingamePlayers = new();
    private readonly Random _random = new();
    private readonly SemaphoreSlim _phaseLock = new(1, 1);

    /// <summary> Stores the current active phase. </summary>
    public IngamePhase? CurrentPhase;
    /// <summary> Stores the current round. </summary>
    public int CurrentRound = 1;
    /// <summary> Gets or sets the ID of the last remaining active player. </summary>
    public Guid? LastRemainingPlayerId { get; set; }

    /// <summary>
    /// Stores one per-player statistics snapshot for every completed round.
    /// </summary>
    public Dictionary<int, Dictionary<Guid, RoundPlayerSnapshot>> RoundHistory { get; } = new();

    private CancellationTokenSource? _phaseTimerCts;
    private CancellationTokenSource? _actionTimerCts;
    private long _phaseStart;

    /// <summary>
    /// Gets the pause manager for this session.
    /// </summary>
    public PauseManager PauseManager { get; }

    /// <summary>
    /// Gets the Unix timestamp (ms) when the current phase is expected to end.
    /// Used by <see cref="PauseManager"/> to calculate remaining time.
    /// </summary>
    public long PhaseExpectedEnd { get; private set; }

    /// <summary>
    /// Gets the Unix timestamp (ms) when the action window for the current phase is expected to end.
    /// </summary>
    public long ActionExpectedEnd { get; private set; }

    /// <summary>
    /// Gets the list of all Poms currently present in the game.
    /// </summary>
    public List<Pom> Poms => Board.AllPoms.ToList();

    /// <summary>
    /// Gets the board state helper for this game session.
    /// </summary>
    public BoardState Board { get; } = new();

    /// <summary>
    /// Gets all players (Players and AI) who are still actively participating in the match.
    /// </summary>
    public IEnumerable<IngamePlayer> Participants => AllParticipants.Where(p => !p.IsEliminated);

    /// <summary>
    /// Gets all players (Players and AI) who are or were part of the match.
    /// </summary>
    public IEnumerable<IngamePlayer> AllParticipants =>
        _ingamePlayers.Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI);

    /// <summary>
    /// Gets a specific player by their ID.
    /// </summary>
    /// <param name="playerId">The ID of the player to retrieve.</param>
    /// <returns>The <see cref="IngamePlayer"/> if found; otherwise, null.</returns>
    public IngamePlayer? GetPlayer(Guid playerId) => _ingamePlayers.GetValueOrDefault(playerId);

    /// <summary>
    /// Initializes a new instance of the <see cref="IngameClass"/> class.
    /// </summary>
    public IngameClass(Session session)
    {
        _session = session;
        PauseManager = new PauseManager(this, _session);
    }

    /// <summary> Handle game start. </summary>
    public async Task HandleGameStarted()
    {
        using var scope = _logger?.BeginScope(
            new Dictionary<string, object> { ["SessionId"] = _session.Id }
        );
        _logger?.LogInformation("Game started for Session {SessionId}.", _session.Id);

        foreach (var player in _session.Players)
        {
            if (player.Role is PlayerRole.PLAYER or PlayerRole.AI)
            {
                _ingamePlayers.TryAdd(player.PlayerId, new IngamePlayer(player));
            }
        }

        CurrentRound = 1;
        RoundHistory.Clear();
        PauseManager.Reset();

        var assignments = DistributeStartTerritories();
        DistributeStartResources(assignments);

        Board.TeamZPosition = MovementPhase.GetRandomWaterPosition(_session, _random);
        MovementPhase.CheckTeamZActivation(this, _session, _random);

        await TransitionToPhase(PhaseType.SUPPLY_PHASE);
    }

    /// <summary>
    /// Transitions the game to the specified phase and starts its lifecycle.
    /// </summary>
    /// <param name="type">The phase to transition to.</param>
    public async Task TransitionToPhase(PhaseType type)
    {
        using var scope = _logger?.BeginScope(
            new Dictionary<string, object> { ["SessionId"] = _session.Id }
        );

        await _phaseLock.WaitAsync();
        try
        {
            if (CurrentPhase?.Type == type)
                return;

            _logger?.LogInformation(
                "Session {SessionId} transitioning from {OldPhase} to {NewPhase} (Round {Round}).",
                _session.Id,
                CurrentPhase?.Type.ToString() ?? "None",
                type,
                CurrentRound
            );

            CancelPhaseTimer();

            if (await PauseManager.ExecutePauseIfRequestedAsync(type))
                return;

            CurrentPhase = CreatePhaseInstance(type);

            await _session.BroadcastMessage(GetCurrentGameState());

            if (CurrentPhase != null)
                await CurrentPhase.StartAsync(CurrentRound);
        }
        finally
        {
            _phaseLock.Release();
        }
    }

    /// <summary>
    /// Factory method to create phase instances.
    /// </summary>
    protected virtual IngamePhase? CreatePhaseInstance(PhaseType type)
    {
        return type switch
        {
            PhaseType.SUPPLY_PHASE => new SupplyPhase(this, _session),
            PhaseType.FIGHT_PHASE => new FightingPhase(this, _session),
            PhaseType.MOVEMENT_PHASE => new MovementPhase(this, _session),
            PhaseType.PLACEMENT_PHASE => new PlacementPhase(this, _session),
            PhaseType.END_PHASE => new EndPhase(this, _session),
            _ => null,
        };
    }

    /// <summary>
    /// Starts a timer for the current phase. When it expires, the game transitions to the next phase.
    /// </summary>
    /// <param name="durationMs">Total duration of the phase in milliseconds.</param>
    /// <param name="expectedEnd">Optional pre-calculated end timestamp. If null, it's calculated from current time.</param>
    public void StartPhaseTimer(int durationMs, long? expectedEnd = null)
    {
        _phaseTimerCts = new CancellationTokenSource();
        _phaseStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        PhaseExpectedEnd = expectedEnd ?? (_phaseStart + durationMs);
        var token = _phaseTimerCts.Token;

        _ = Task.Run(
            async () =>
            {
                try
                {
                    await Task.Delay(durationMs, token);
                    await OnPhaseTimerExpired();
                }
                catch (OperationCanceledException)
                {
                    // Timer was canceled (e.g., phase skipped or forced transition)
                }
            },
            token
        );
    }

    /// <summary>
    /// Starts a timer specifically for the action duration of a phase.
    /// When it expires, timeout checks are performed.
    /// </summary>
    public void StartActionTimer(int durationMs)
    {
        _actionTimerCts = new CancellationTokenSource();
        ActionExpectedEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + durationMs;
        var token = _actionTimerCts.Token;

        _ = Task.Run(
            async () =>
            {
                try
                {
                    await Task.Delay(durationMs, token);
                    await OnActionTimerExpired();
                }
                catch (OperationCanceledException)
                {
                    // Timer was canceled
                }
            },
            token
        );
    }

    /// <summary>
    /// Cancels the current phase timer.
    /// </summary>
    public void CancelPhaseTimer()
    {
        _phaseTimerCts?.Cancel();
        _phaseTimerCts = null;
        _actionTimerCts?.Cancel();
        _actionTimerCts = null;
    }

    private async Task OnActionTimerExpired()
    {
        if (CurrentPhase != null)
        {
            // Check for timeouts
            foreach (var player in Participants)
            {
                if (
                    player.Client.Role is PlayerRole.PLAYER or PlayerRole.AI
                    && !CurrentPhase.HasSubmittedAction(player.Client.PlayerId)
                )
                {
                    _logger?.LogWarning(
                        "Player {PlayerName} ({PlayerId}) timed out in {PhaseType}.",
                        player.Client.Name,
                        player.Client.PlayerId,
                        CurrentPhase.Type
                    );

                    await player.Client.RecordViolationAsync(ErrorCode.TIMEOUT_ERROR, null);
                }
            }
        }
    }

    private async Task OnPhaseTimerExpired()
    {
        await AdvanceToNextPhase();
    }

    private async Task AdvanceToNextPhase()
    {
        if (CurrentPhase == null)
            return;

        await CurrentPhase.OnTimerExpiredAsync();

        var nextPhase = CurrentPhase.Type switch
        {
            PhaseType.SUPPLY_PHASE => PhaseType.PLACEMENT_PHASE,
            PhaseType.PLACEMENT_PHASE => PhaseType.MOVEMENT_PHASE,
            PhaseType.MOVEMENT_PHASE => PhaseType.FIGHT_PHASE,
            PhaseType.FIGHT_PHASE => PhaseType.END_PHASE,
            PhaseType.END_PHASE => PhaseType.SUPPLY_PHASE,
            _ => PhaseType.SUPPLY_PHASE,
        };

        if (nextPhase == PhaseType.SUPPLY_PHASE)
        {
            foreach (var player in _ingamePlayers.Values)
            {
                player.ResetRoundState();
            }

            CurrentRound++;
            MovementPhase.CheckTeamZActivation(this, _session, _random);
        }

        await TransitionToPhase(nextPhase);
    }

    /// <summary>
    /// Handles the logic when a player leaves the session during the ingame phase.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player who left.</param>
    public async Task HandlePlayerLeft(Guid playerId)
    {
        if (_ingamePlayers.TryGetValue(playerId, out var player))
        {
            _logger?.LogInformation(
                "Player {PlayerName} ({PlayerId}) left the game.",
                player.Client.Name,
                playerId
            );

            player.IsEliminated = true;
        }

        await BroadcastPlayerInfoAsync();

        var activeParticipants = Participants.ToList();
        if (activeParticipants.Count == 1)
        {
            LastRemainingPlayerId = activeParticipants[0].Client.PlayerId;
            _logger?.LogInformation(
                "Only one active player left: {PlayerName} ({PlayerId}). Storing as last remaining player.",
                activeParticipants[0].Client.Name,
                LastRemainingPlayerId
            );
        }
    }

    /// <summary>
    /// Handles the logic when a player joins the session during the ingame phase.
    /// </summary>
    /// <param name="client">The connected client representing the player.</param>
    public async Task HandlePlayerJoined(ConnectedClient client)
    {
        _logger?.LogInformation(
            "Spectator {PlayerName} ({PlayerId}) joined the game.",
            client.Name,
            client.PlayerId
        );

        if (_session.IsGameRunning)
        {
            await SendFullSyncToClient(client);
            await BroadcastPlayerInfoAsync();
        }
    }

    /// <summary>
    /// Handles the logic when a player reconnects to the session during the ingame phase.
    /// </summary>
    /// <param name="client">The connected client representing the reconnected player.</param>
    public async Task HandlePlayerReconnected(ConnectedClient client)
    {
        _logger?.LogInformation(
            "Player {PlayerName} ({PlayerId}) reconnected to the game.",
            client.Name,
            client.PlayerId
        );

        if (_ingamePlayers.TryGetValue(client.PlayerId, out var ingamePlayer))
            ingamePlayer.ReconnectClient(client);
        else if (client.Role is PlayerRole.PLAYER or PlayerRole.AI)
        {
            _ingamePlayers.TryAdd(client.PlayerId, new IngamePlayer(client));
        }

        if (_session.IsGameRunning)
        {
            await SendFullSyncToClient(client);
            await BroadcastPlayerInfoAsync();
        }
    }

    private async Task SendFullSyncToClient(ConnectedClient client)
    {
        await client.SendAsync(GetCurrentGameState());

        if (CurrentPhase != null)
        {
            int animationDuration = _session.MatchConfig.GetAnimationDuration(CurrentPhase.Type);

            await client.SendAsync(
                new PhaseStartData
                {
                    Phase = CurrentPhase.Type,
                    Round = CurrentRound,
                    ActionEnd = PhaseExpectedEnd - animationDuration,
                    PhaseEnd = PhaseExpectedEnd,
                }
            );
        }

        if (PauseManager.IsPaused)
            await client.SendAsync(
                new PausedData { Paused = true, TimerStart = PauseManager.PauseStartedAtMs }
            );
    }

    /// <summary>
    /// Processes a message sent by a player during the ingame phase.
    /// </summary>
    /// <param name="client">The client that sent the message.</param>
    /// <param name="payload">The message payload.</param>
    public async Task PlayerSentMessage(ConnectedClient client, object payload)
    {
        if (payload is LeaveSessionData leaveSession)
        {
            await HandleLeaveSession(client, leaveSession);
            return;
        }

        if (payload is PauseRequestData pauseRequest)
        {
            await PauseManager.HandlePauseRequestAsync(client, pauseRequest);
            return;
        }

        if (PauseManager.IsPaused)
        {
            throw new ProtocolViolationException(ErrorCode.CANT_DO_ACTION_WHILE_PAUSED, null);
        }

        // Check if the action window is still open
        if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() > ActionExpectedEnd)
        {
            throw new ProtocolViolationException(
                ErrorCode.FORBIDDEN_PHASE_ACTION,
                "The action window for this phase has closed. No more actions are accepted during animations."
            );
        }

        if (client.Role == PlayerRole.SPECTATOR)
        {
            throw new ProtocolViolationException(ErrorCode.SPECTATOR_CANT_SUBMIT_ACTION);
        }

        if (!_ingamePlayers.TryGetValue(client.PlayerId, out var ingamePlayer))
            return;

        if (ingamePlayer.IsEliminated)
        {
            throw new ProtocolViolationException(
                ErrorCode.FORBIDDEN_PHASE_ACTION,
                "Eliminated players cannot perform game actions."
            );
        }

        bool handled = false;
        if (CurrentPhase != null)
        {
            handled = await CurrentPhase.HandleMessageAsync(ingamePlayer, payload);
        }

        if (!handled)
        {
            throw new ProtocolViolationException(
                ErrorCode.FORBIDDEN_PHASE_ACTION, // NOTE: This might not be the correct error code
                $"The message type {payload.UncheckedToMessage().Type.ToString()} is not permitted during the {CurrentPhase?.Type.ToString() ?? "Lobby"} phase."
            );
        }
    }

    /// <summary>
    /// Constructs and returns a comprehensive snapshot of the current game state, including player resources,
    /// </summary>
    private GameStateData GetCurrentGameState()
    {
        return new GameStateData
        {
            Players = AllParticipants
                .Select(p => new GameStatePlayer
                {
                    PlayerId = p.Client.PlayerId,
                    Berries = p.Berries,
                })
                .ToList(),
            Poms = Board.AllPoms.ToList(),
            Territory = Board
                .Territories.Select(kvp => new Territory
                {
                    X = kvp.Key.X,
                    Y = kvp.Key.Y,
                    OwnerId = kvp.Value.OwnerPlayerId,
                })
                .ToList(),
        };
    }

    /// <summary>
    /// Randomly assigns each player a starting territory and returns the mapping.
    /// </summary>
    private Dictionary<Guid, (int X, int Y)> DistributeStartTerritories()
    {
        var assignments = new Dictionary<Guid, (int X, int Y)>();
        var acceptableStartTerritories = _session
            .BoardConfig.Tiles
            .Where(t => t.Type is TileType.STARTFIELD)
            .ToList();

        foreach (var player in Participants)
        {
            var randomIndex = _random.Next(acceptableStartTerritories.Count);
            var startingTile = acceptableStartTerritories[randomIndex];
            var coords = (startingTile.X, startingTile.Y);

            // no sure if there is already initialization of the tiles/territories if so, not needed, we can just change the Owner
            Board.Territories.AddOrUpdate(
                coords,
                new TerritoryState { OwnerPlayerId = player.Client.PlayerId },
                (_, existing) =>
                {
                    existing.OwnerPlayerId = player.Client.PlayerId;
                    return existing;
                }
            );

            player.TrackGainedTile();

            assignments[player.Client.PlayerId] = coords;
            acceptableStartTerritories.RemoveAt(randomIndex);
        }

        return assignments;
    }

    /// <summary>
    /// Distributes initial berries and Poms to all players based on the match configuration.
    /// Poms are placed in the player's assigned starting territory.
    /// </summary>
    private void DistributeStartResources(Dictionary<Guid, (int X, int Y)> assignments)
    {
        var economy = _session.MatchConfig.Economy.Start;

        foreach (var player in Participants)
        {
            player.AddBerries(economy.Berries);

            if (assignments.TryGetValue(player.Client.PlayerId, out var coords))
            {
                foreach (var (type, count) in economy.Poms)
                {
                    for (int i = 0; i < count; i++)
                    {
                        Board.AddPom(
                            new Pom
                            {
                                PomId = Guid.NewGuid(),
                                OwnerId = player.Client.PlayerId,
                                Type = type,
                                X = coords.X,
                                Y = coords.Y,
                            }
                        );
                    }
                }
            }
        }
    }

    /// <summary>
    /// Gracefully closes the session by disconnecting all players and removing the session from the manager.
    /// This ensures a fresh lobby can be created and player names are freed.
    /// </summary>
    public async Task DisconnectAllPlayerAndDeleteSession()
    {
        _logger?.LogInformation("Deleting Session {SessionId}.", _session.Id);

        await _session.EndSessionAsync();
    }

    private async Task HandleLeaveSession(ConnectedClient client, LeaveSessionData data)
    {
        await client.LeaveSessionAsync();
        await _session.RemovePlayerAsync(client.PlayerId);
    }

    /// <summary>
    /// Broadcasts the current player and spectator information to all connected clients.
    /// </summary>
    public async Task BroadcastPlayerInfoAsync()
    {
        var playerInfo = new PlayerInfoData
        {
            TimerStart = _phaseStart,
            SessionId = _session.Id,
            MaxPlayers = _session.BoardConfig.MaxPlayers,
            RoomId = _session.ChatRoomId,
            ChatUrl = _session.ChatUrl,
            Players = AllParticipants
                .Select(p => new PlayerEntry
                {
                    PlayerId = p.Client.PlayerId,
                    Name = p.Client.Name,
                    Role = p.Client.Role,
                    Character = p.Client.SelectedCharacter,
                    Ready = true,
                })
                .ToList(),
            Spectators = _session.Players
                .Where(c => c.Role == PlayerRole.SPECTATOR)
                .Select(c => c.Name)
                .ToList(),
            GameRunning = _session.IsGameRunning,
        };

        await _session.BroadcastMessage(playerInfo);
    }
}
