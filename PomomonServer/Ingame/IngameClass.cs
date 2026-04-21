using System.Collections.Concurrent;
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
    /// Gets the list of all Poms currently present in the game.
    /// </summary>
    public List<Pom> Poms => Board.AllPoms.ToList();

    /// <summary>
    /// Gets the board state helper for this game session.
    /// </summary>
    public BoardState Board { get; } = new();

    private IEnumerable<IngamePlayer> Participants =>
        _ingamePlayers.Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI);

    /// <summary>
    /// Initializes a new instance of the <see cref="IngameClass"/> class and sets up event handlers.
    /// </summary>
    public IngameClass(Session session)
    {
        _session = session;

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

        DistributeStartTerritories();
        await TransitionToPhase(PhaseType.SUPPLY_PHASE);
    }

    /// <summary>
    /// Broadcasts the current authoritative game state to all clients.
    /// </summary>
    private async Task SendGameStateAsync()
    {
        var gameState = new GameStateData
        {
            Players = _ingamePlayers
                .Values.Select(p => new GameStatePlayer
                {
                    PlayerId = p.Client.PlayerId,
                    Berries = p.Berries,
                })
                .ToList(),
            // TODO: Replace with actual Pom logic
            Poms = new List<Pom>(),
            // TODO: Replace with actual Territory logic
            Territory = new List<Territory>(),
        };

        await _session.BroadcastMessage(gameState);
    }

    /// <summary>
    /// Transitions the game to the specified phase and starts its lifecycle.
    /// </summary>
    /// <param name="type">The phase to transition to.</param>
    /// <param name="gameStart">Decides, whether to send broadcast or not</param>
    public async Task TransitionToPhase(PhaseType type, bool gameStart = true)
    {
        _phaseTimerCts?.Cancel();

        _currentPhase = CreatePhaseInstance(type);

        if (_currentPhase != null)
        {
            if (!gameStart)
                await _session.BroadcastMessage(GetCurrentGameState());
            await _currentPhase.StartAsync(_currentRound);
        }

        await SendGameStateAsync();
    }

    /// <summary>
    /// Factory method to create phase instances.
    /// </summary>
    protected virtual IngamePhase? CreatePhaseInstance(PhaseType type)
    {
        return type switch
        {
            PhaseType.FIGHT_PHASE => new FightingPhase(this, _session),
            PhaseType.MOVEMENT_PHASE => new MovementPhase(this, _session),
            // TODO: Add other phase classes
            _ => null,
        };
    }

    /// <summary>
    /// Starts a timer for the current phase. When it expires, the game transitions to the next phase.
    /// </summary>
    /// <param name="durationMs">Total duration of the phase in milliseconds.</param>
    public void StartPhaseTimer(int durationMs)
    {
        _phaseTimerCts = new CancellationTokenSource();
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
                    // Timer was cancelled (e.g., phase skipped or forced transition)
                }
            },
            token
        );
    }

    private async Task OnPhaseTimerExpired()
    {
        if (_currentPhase != null)
        {
            await _currentPhase.OnTimerExpiredAsync();
        }
        await AdvanceToNextPhase();
    }

    private async Task AdvanceToNextPhase()
    {
        if (_currentPhase == null)
            return;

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
            _currentRound++;
            if (_currentRound > _session.MatchConfig.Match.MaxRounds)
            {
                // TODO: Trigger Victory/End of Match logic
                return;
            }
        }

        await TransitionToPhase(nextPhase);
    }

    private async Task HandlePlayerLeft(Guid playerId)
    {
        _ingamePlayers.TryRemove(playerId, out _);
    }

    private async Task HandlePlayerReconnected(ConnectedClient client)
    {
        if (_ingamePlayers.TryGetValue(client.PlayerId, out var ingamePlayer))
            ingamePlayer.ReconnectClient(client);
        else if (client.Role is PlayerRole.PLAYER or PlayerRole.AI)
        {
            _ingamePlayers.TryAdd(client.PlayerId, new IngamePlayer(client));
        }
    }

    private async Task PlayerSentMessage(ConnectedClient client, object payload)
    {
        if (!_ingamePlayers.TryGetValue(client.PlayerId, out var ingamePlayer))
            return;

        bool handled = false;
        if (_currentPhase != null)
        {
            handled = await _currentPhase.HandleMessageAsync(ingamePlayer, payload);
        }

        if (!handled)
        {
            throw new ProtocolViolationException(
                ErrorCode.FORBIDDEN_PHASE_ACTION,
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
                .Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI)
                .Select(p => new GameStatePlayer
                {
                    PlayerId = p.Client.PlayerId,
                    Berries = 0, // TODO: Get actual berry counts from game state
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
    /// Randomly assigns each player a starting territory from the list of acceptable start fields defined in the board configuration.
    /// Ensures that no two players start on the same tile and that all assigned tiles are valid starting positions.
    /// Not assigned starting territories are left as such and unoccupied.
    /// </summary>
    private void DistributeStartTerritories()
    {
        var acceptableStartTerritories = _session
            .BoardConfig.Tiles // TODO: Incorporate boardconfig more to states??
            .Where(t => t.Type is TileType.STARTFIELD)
            .ToList();

        foreach (var player in Participants)
        {
            var randomIndex = _random.Next(acceptableStartTerritories.Count);
            var startingTile = acceptableStartTerritories[randomIndex];

            // not sure if there is already initialization of the tiles/territories if so, not needed, we can just change the Owner
            Board.Territories.AddOrUpdate(
                (startingTile.X, startingTile.Y),
                new TerritoryState { OwnerPlayerId = player.Client.PlayerId },
                (coords, existing) =>
                {
                    existing.OwnerPlayerId = player.Client.PlayerId;
                    return existing;
                }
            );

            acceptableStartTerritories.RemoveAt(randomIndex);
        }
    }

    /// <summary>
    /// Returns the total number of territories currently owned by the specified player.
    /// </summary>
    /// <param name="playerId"></param>
    /// <returns></returns>
    public int GetTerritoryCount(Guid playerId)
    {
        // TODO: needs to be made efficient and territory count for each player need to be safed throughout each phase
        var count = 0;

        foreach (var kvp in Board.Territories)
        {
            if (kvp.Value.OwnerPlayerId == playerId)
            {
                count++;
            }
        }
        return count;
    }
}
