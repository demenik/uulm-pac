using System.Collections.Concurrent;
using PomomonServer.Ingame.Phases;
using PomomonServer.Ingame.States;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Represents the ingame state and behavior for a session, orchestrating the transitions between game phases.
/// </summary>
public class IngameClass
{
    private readonly Session _session;
    private readonly ConcurrentDictionary<Guid, IngamePlayer> _ingamePlayers = new();
    private readonly Random _random = new();

    private IngamePhase? _currentPhase;
    private int _currentRound = 1;
    private CancellationTokenSource? _phaseTimerCts;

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
    /// Gets the list of all Poms currently present in the game.
    /// </summary>
    public List<Pom> Poms => Board.AllPoms.ToList();

    /// <summary>
    /// Gets the board state helper for this game session.
    /// </summary>
    public BoardState Board { get; } = new();

    /// <summary>
    /// Maintains a history of player statistics at the end of each round for the victory-screen.
    /// Key is the round number, value is a mapping from player ID to their statistics snapshot.
    /// </summary>
    public readonly Dictionary<int, Dictionary<Guid, RoundPlayerSnapshot>> RoundHistory = new();

    /// <summary>
    /// Gets all players (Players and AI) who are still actively participating in the match.
    /// </summary>
    public IEnumerable<IngamePlayer> Participants =>
        AllParticipants.Where(p => !p.IsEliminated);

    /// <summary>
    /// Gets all players (Players and AI) who are or were part of the match.
    /// </summary>
    public IEnumerable<IngamePlayer> AllParticipants =>
        _ingamePlayers.Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI);

    /// <summary>
    /// Saves a snapshot of the current game state for all players at the end of a round, storing it in the RoundHistory dictionary.
    /// </summary>
    public void SaveRoundSnapshot()
    {
        RoundHistory[_currentRound] = AllParticipants.ToDictionary(
            p => p.Client.PlayerId,
            p => new RoundPlayerSnapshot
            {
                TerritoryCount = Board.GetTerritoryCount(p.Client.PlayerId),
                PomCount = Board.GetPomCount(p.Client.PlayerId),
                BerryCount = p.Berries,
                WonFights = p.WonFightsThisRound,
                ArenaCount = Board.GetArenaCount(p.Client.PlayerId, _session.BoardConfig),
                BerryFarmCount = Board.GetFarmCount(p.Client.PlayerId, _session.BoardConfig)
            }
        );
    }

    /// <summary>
    /// Gets a specific player by their ID.
    /// </summary>
    /// <param name="playerId">The ID of the player to retrieve.</param>
    /// <returns>The <see cref="IngamePlayer"/> if found; otherwise, null.</returns>
    public IngamePlayer? GetPlayer(Guid playerId) => _ingamePlayers.GetValueOrDefault(playerId);

    /// <summary>
    /// Initializes a new instance of the <see cref="IngameClass"/> class and sets up event handlers.
    /// </summary>
    public IngameClass(Session session)
    {
        _session = session;
        PauseManager = new PauseManager(this, _session);

        _session.OnPlayerJoined += HandlePlayerJoined;
        _session.OnPlayerLeft += HandlePlayerLeft;
        _session.OnPlayerReconnected += HandlePlayerReconnected;
        _session.OnGameStarted += HandleGameStarted;

        _session.OnPlayerMessage += PlayerSentMessage;
    }

    private async Task HandleGameStarted()
    {
        foreach (var player in _session.Players)
        {
            if (player.Role is PlayerRole.PLAYER or PlayerRole.AI)
            {
                _ingamePlayers.TryAdd(player.PlayerId, new IngamePlayer(player));
            }
        }

        _currentRound = 1;
        PauseManager.Reset();

        var assignments = DistributeStartTerritories();
        DistributeStartResources(assignments);

        await TransitionToPhase(PhaseType.SUPPLY_PHASE);
    }

    /// <summary>
    /// Transitions the game to the specified phase and starts its lifecycle.
    /// </summary>
    /// <param name="type">The phase to transition to.</param>
    public async Task TransitionToPhase(PhaseType type)
    {
        CancelPhaseTimer();

        if (await PauseManager.ExecutePauseIfRequestedAsync(type))
        {
            return;
        }

        _currentPhase = CreatePhaseInstance(type);

        await _session.BroadcastMessage(GetCurrentGameState());

        if (_currentPhase != null)
        {
            await _currentPhase.StartAsync(_currentRound);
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
    /// Cancels the current phase timer.
    /// </summary>
    public void CancelPhaseTimer()
    {
        _phaseTimerCts?.Cancel();
        _phaseTimerCts = null;
    }

    private async Task OnPhaseTimerExpired()
    {
        await AdvanceToNextPhase();
    }

    private async Task AdvanceToNextPhase()
    {
        if (_currentPhase == null)
            return;

        await _currentPhase.OnTimerExpiredAsync();

        var nextPhase = _currentPhase.Type switch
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

            _currentRound++;
        }

        await TransitionToPhase(nextPhase);
    }

    /// <summary>
    /// Handles the victory of a player, broadcasting the result and stopping the game.
    /// </summary>
    /// <param name="winnerId">The ID of the winner.</param>
    /// <param name="reason">The reason for victory.</param>
    public async Task HandleVictory(Guid winnerId, WinReason reason)
    {
        CancelPhaseTimer();
        _currentPhase = null;

        var victoryData = new VictoryData
        {
            PomomonArenaChampion = winnerId,
            WinReason = reason,
            PlayerStats = AllParticipants.Select(p => p.Stats).ToList(),
            RoundStats = RoundHistory.ToDictionary(
                kvp => kvp.Key.ToString(),
                kvp => kvp.Value
            )
        };

        await _session.BroadcastMessage(victoryData);
    }

    private async Task HandlePlayerLeft(Guid playerId)
    {
        if (_ingamePlayers.TryGetValue(playerId, out var player))
        {
            player.IsEliminated = true;
        }
    }

    private async Task HandlePlayerJoined(ConnectedClient client)
    {
        if (_session.IsGameRunning)
            await SendFullSyncToClient(client);
    }

    private async Task HandlePlayerReconnected(ConnectedClient client)
    {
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

        if (_currentPhase != null)
        {
            var durations = _session.MatchConfig.Durations;
            int animationDuration = _currentPhase.Type switch
            {
                PhaseType.SUPPLY_PHASE => durations.SupplyAnimation,
                PhaseType.PLACEMENT_PHASE => durations.PlaceAnimation,
                PhaseType.MOVEMENT_PHASE => durations.MoveAnimation,
                PhaseType.FIGHT_PHASE => durations.FightingAnimation,
                PhaseType.END_PHASE => durations.EndAnimation,
                _ => 0,
            };

            await client.SendAsync(
                new PhaseStartData
                {
                    Phase = _currentPhase.Type,
                    Round = _currentRound,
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

    private async Task PlayerSentMessage(ConnectedClient client, object payload)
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
        if (_currentPhase != null)
        {
            handled = await _currentPhase.HandleMessageAsync(ingamePlayer, payload);
        }

        if (!handled)
        {
            throw new InvalidMessageException(
                null,
                $"The message type {payload.GetType().Name} is not permitted during the {_currentPhase?.Type.ToString() ?? "Lobby"} phase."
            );
        }
    }

    /// <summary>
    /// Can be called by a phase to indicate that it is finished early (e.g., all players ready).
    /// </summary>
    public async Task SignalPhaseDone()
    {
        await AdvanceToNextPhase();
    }

    /// <summary>
    /// Constructs and returns a comprehensive snapshot of the current game state, including player resources,
    /// </summary>
    private GameStateData GetCurrentGameState() // TODO: Send when spectator connected to running game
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
            .BoardConfig.Tiles // TODO: Incorporate boardconfig more to states??
            .Where(t => t.Type is TileType.STARTFIELD)
            .ToList();

        foreach (var player in Participants)
        {
            var randomIndex = _random.Next(acceptableStartTerritories.Count);
            var startingTile = acceptableStartTerritories[randomIndex];
            var coords = (startingTile.X, startingTile.Y);

            // not sure if there is already initialization of the tiles/territories if so, not needed, we can just change the Owner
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
    /// Returns a list of territories that have changed ownership throughout a round.
    /// </summary>
    /// <returns></returns>
    public List<Territory> GetChangedTerritories()
    {
        var changedTerritories = new List<Territory>();
        var listMinPomsForCapture = _session.MatchConfig.Match.PomsToCaptureTile;

        foreach (var (coords, state) in Board.Territories)
        {
            var teamCounts = state
                .Teams.Select(t => new { OwnerId = t.Key, Count = t.Value.TotalCount })
                .OrderByDescending(x => x.Count)
                .ToList();

            if (teamCounts.Count == 0)
                continue;

            var strongest = teamCounts[0];

            var hasTieForFirst = teamCounts.Count > 1 && teamCounts[1].Count == strongest.Count;
            if (hasTieForFirst)
                continue;

            if (!_session.BoardConfig.TileMap.TryGetValue(coords, out var tile))
                continue;

            int minPomsForCapture = tile.Type switch
            {
                TileType.NORMAL => listMinPomsForCapture.GetValueOrDefault(TileType.NORMAL),
                TileType.ARENA => listMinPomsForCapture.GetValueOrDefault(TileType.ARENA),
                TileType.BERRYFARM => listMinPomsForCapture.GetValueOrDefault(TileType.BERRYFARM),
                TileType.STARTFIELD => listMinPomsForCapture.GetValueOrDefault(TileType.STARTFIELD),
                _ => listMinPomsForCapture.GetValueOrDefault(TileType.NORMAL),
            };

            if (strongest.Count < minPomsForCapture)
                continue;

            if (state.OwnerPlayerId == strongest.OwnerId)
                continue;

            changedTerritories.Add(
                new Territory
                {
                    X = coords.X,
                    Y = coords.Y,
                    OwnerId = strongest.OwnerId,
                }
            );
        }

        return changedTerritories;
    }

    /// <summary>
    /// Applies the specified territory ownership changes to the board state and saves a snapshot of the game state after applying the changes.
    /// </summary>
    /// <param name="changes">ChangedTerritories</param>
    public void ApplyTerritoryOwnershipChanges(List<Territory> changes)
    {
        foreach (var change in changes)
        {
            var state = Board.GetOrCreateTerritory(change.X, change.Y);

            if (state.OwnerPlayerId != change.OwnerId)
            {
                if (state.OwnerPlayerId.HasValue)
                {
                    var previousOwner = GetPlayer(state.OwnerPlayerId.Value);
                    previousOwner?.TrackLostTile();
                }
                if (change.OwnerId.HasValue)
                {
                    var newOwner = GetPlayer(change.OwnerId.Value);
                    newOwner?.TrackGainedTile();
                }
            }

            state.OwnerPlayerId = change.OwnerId;
        }
    }
}
