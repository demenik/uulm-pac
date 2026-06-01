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
    private CancellationTokenSource? _phaseTimerCts;
    private CancellationTokenSource? _actionTimerCts;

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
    /// Gets whether Team-Z is currently active in the match.
    /// </summary>
    public bool IsTeamZActive { get; private set; } = false;

    /// <summary>
    /// Gets the current coordinate of Team-Z on the board.
    /// </summary>
    public Coordinate? TeamZPosition { get; private set; } = null;

    /// <summary>
    /// Initializes or updates the position of Team-Z on a random water field of the board configuration.
    /// </summary>
    public void InitializeTeamZPosition()
    {
        var waterCoords = _session.BoardConfig.WaterRoutes.SelectMany(route => route).ToList();
        if (waterCoords.Count > 0)
        {
            var randomWater = waterCoords[_random.Next(waterCoords.Count)];
            TeamZPosition = new Coordinate { X = randomWater.X, Y = randomWater.Y };
        }
        else
        {
            // Fallback if no water routes are configured
            TeamZPosition = new Coordinate { X = 0, Y = 0 };
        }
    }

    /// <summary>
    /// Checks and updates the Team-Z activation status based on the current round.
    /// </summary>
    public void CheckTeamZActivation()
    {
        int startRound = _session.MatchConfig.Match.TeamZStartRound;
        if (CurrentRound >= startRound)
        {
            if (!IsTeamZActive)
            {
                IsTeamZActive = true;
                InitializeTeamZPosition();
                _logger?.LogInformation("Team-Z has become active in round {Round} and placed at ({X}, {Y}).", CurrentRound, TeamZPosition?.X, TeamZPosition?.Y);
            }
        }
        else
        {
            IsTeamZActive = false;
        }
    }

    /// <summary>
    /// Gets the coordinates of the territories visited by Team-Z during the last movement phase.
    /// </summary>
    public List<Coordinate> LastTeamZRoute { get; private set; } = new();

    /// <summary>
    /// Executes the Team-Z movement logic at the end of the movement phase.
    /// Identifies territories with the most Poms, shuffles them if tied,
    /// sequentially "visits" them, and then escapes to a random water field.
    /// </summary>
    public void ExecuteTeamZMovement()
    {
        LastTeamZRoute = new List<Coordinate>();

        if (!IsTeamZActive)
            return;

        int maxPoms = 0;
        foreach (var tile in _session.BoardConfig.Tiles)
        {
            int count = Board.GetTotalPomsAt(tile.X, tile.Y);
            if (count > maxPoms)
            {
                maxPoms = count;
            }
        }

        // Only visit if there are actually Poms on the board
        if (maxPoms <= 0)
            return;

        var targetTiles = _session.BoardConfig.Tiles
            .Where(tile => Board.GetTotalPomsAt(tile.X, tile.Y) == maxPoms)
            .ToList();

        // Shuffle tied territories for a random visiting order
        var visitedTiles = targetTiles.OrderBy(_ => _random.Next()).ToList();

        foreach (var tile in visitedTiles)
        {
            var coord = new Coordinate { X = tile.X, Y = tile.Y };
            TeamZPosition = coord;
            LastTeamZRoute.Add(coord);

            // Execute theft for this territory
            if (Board.Territories.TryGetValue((tile.X, tile.Y), out var territoryState))
            {
                if (territoryState.OwnerPlayerId != null)
                {
                    // Controlled territory: only the owner player loses poms
                    ExecuteTheft(territoryState, territoryState.OwnerPlayerId.Value);
                }
                else
                {
                    // Neutral territory: all trainers present in this territory lose poms
                    var playerIds = territoryState.Teams.Keys.ToList();
                    foreach (var playerId in playerIds)
                    {
                        ExecuteTheft(territoryState, playerId);
                    }
                }
            }
        }

        // Escape back to a random water field after the visits
        InitializeTeamZPosition();
    }

    /// <summary>
    /// Executes the Pom theft for a single player's team in the specified territory.
    /// Deducts a percentage of Poms from each PomType (FIRE, WATER, PLANT) and rounds down.
    /// </summary>
    private void ExecuteTheft(States.TerritoryState territory, Guid playerId)
    {
        if (territory.Teams.TryGetValue(playerId, out var team))
        {
            float stealPercentage = _session.MatchConfig.Match.TeamZStealPercentage;

            var pomsByType = new Dictionary<PomType, List<Pom>>();
            foreach (PomType type in Enum.GetValues<PomType>())
            {
                pomsByType[type] = team.Poms.Values.Where(p => p.Type == type).ToList();
            }

            foreach (var kvp in pomsByType)
            {
                PomType type = kvp.Key;
                List<Pom> pomsOfThisType = kvp.Value;
                int count = pomsOfThisType.Count;

                int stealCount = (int)Math.Floor(count * stealPercentage);

                for (int i = 0; i < stealCount && i < pomsOfThisType.Count; i++)
                {
                    Board.RemovePom(pomsOfThisType[i]);
                }
            }
        }
    }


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
        PauseManager.Reset();

        var assignments = DistributeStartTerritories();
        DistributeStartResources(assignments);

        InitializeTeamZPosition();
        CheckTeamZActivation();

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
        PhaseExpectedEnd = expectedEnd ?? (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + durationMs);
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
            CheckTeamZActivation();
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
            await SendFullSyncToClient(client);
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
            await SendFullSyncToClient(client);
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
            Players = Participants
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
    public void DisconnectAllPlayerAndDeleteSession()
    {
        _logger?.LogInformation("Deleting Session {SessionId}.", _session.Id);

        _session.EndSessionAsync();
    }
}
