using System.Collections.Concurrent;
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

    private IngamePhase? _currentPhase;
    private int _currentRound = 1;
    private CancellationTokenSource? _phaseTimerCts;

    private IEnumerable<IngamePlayer> Participants =>
        _ingamePlayers.Values.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI);

    /// <summary>
    /// Maps tile coordinates to the owning player's ID, representing territory control on the board.
    /// </summary>
    private readonly ConcurrentDictionary<(int X, int Y), Guid> _territories = new();

    /// <summary>
    /// Gets the number of territories currently controlled by the specified player.
    /// </summary>
    public int GetTerritoryCount(Guid playerId)
        => _territories.Values.Count(id => id == playerId);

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
            _ingamePlayers.TryAdd(player.PlayerId, new IngamePlayer(player)); // TODO Maybe list for Spectators
        }

        _currentRound = 1;

        DistributeStartTerritories();
        await TransitionToPhase(PhaseType.SUPPLY_PHASE);
    }

    /// <summary>
    /// Transitions the game to the specified phase and starts its lifecycle.
    /// </summary>
    /// <param name="gameStart">Decides, whether to send broadcast or not</param>
    public async Task TransitionToPhase(PhaseType type, bool gameStart = true)
    {
        _phaseTimerCts?.Cancel();


        _currentPhase = CreatePhaseInstance(type);

        if (_currentPhase != null)
        {
            if (!gameStart) await _session.BroadcastMessage(GetCurrentGameState());
            await _currentPhase.StartAsync(_currentRound);
        }
    }

    /// <summary>
    /// Factory method to create phase instances.
    /// </summary>
    protected virtual IngamePhase? CreatePhaseInstance(PhaseType type)
    {
        // TODO: Add switch statement with phase classes
        return null;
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
        else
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
            await client.SendErrorAsync(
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
            Players = Participants.Where(p => p.Client.Role is PlayerRole.PLAYER or PlayerRole.AI)
                .Select(p => new GameStatePlayer
                {
                    PlayerId = p.Client.PlayerId,
                    Berries = 0, // TODO: Get actual berry counts from game state
                }).ToList(),
            Poms = new List<Pom>(), // TODO: Get actual list of Poms from game state
            Territory = _territories.Select(kvp => new Territory
            {
                X = kvp.Key.X,
                Y = kvp.Key.Y,
                OwnerId = kvp.Value,
            }).ToList(),
        };
    }

    /// <summary>
    /// Randomly assigns each player a starting territory from the list of acceptable start fields defined in the board configuration.
    /// Ensures that no two players start on the same tile and that all assigned tiles are valid starting positions.
    /// Not assigned starting territories are left as such and unoccupied.
    /// </summary>
    private void DistributeStartTerritories()
    {
        var acceptableStartTerritories = _session.BoardConfig.Tiles
            .Where(t => t.Type is TileType.STARTFIELD)
            .ToList();

        var random = new Random();
        foreach (var player in Participants)
        {
            var randomIndex = random.Next(acceptableStartTerritories.Count);
            var startingTile = acceptableStartTerritories[randomIndex];

            _territories.TryAdd((startingTile.X, startingTile.Y), player.Client.PlayerId);

            acceptableStartTerritories.RemoveAt(randomIndex);
        }
    }
}
