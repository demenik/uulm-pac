using System.Text.Json;
using PomomonAI.Configuration;
using PomomonAI.MCTS;
using PomomonAI.Network;
using PomomonAI.State;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public class GameManager
{
    private readonly ClientState _state;
    private readonly ServerConnectionService _network;
    private readonly AIConfig _config;
    private readonly HeuristicWeights _weights;
    private readonly MctsSearchManager _searchManager;
    private readonly List<MctsSearchStats> _gameStats = new();
    private readonly GameStatisticsTracker _statsTracker;

    /// <summary> Optimized simulation state for MCTS. Updated alongside ClientState. </summary>
    public SimGameState SimState;

    /// <summary> Maps external Guids to internal short IDs for performance. </summary>
    public GuidMapper Mapper = new();

    /// <summary>
    /// Gets a value indicating whether the game is currently paused.
    /// </summary>
    public bool IsPaused { get; private set; }

    private bool _isInitialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameManager"/> class.
    /// </summary>
    /// <param name="state">The client state.</param>
    /// <param name="networkService">The network service.</param>
    /// <param name="config">The AI configuration.</param>
    /// <param name="statsTracker">The game statistics tracker.</param>
    public GameManager(
        ClientState state,
        ServerConnectionService networkService,
        AIConfig config,
        GameStatisticsTracker statsTracker
    )
    {
        _state = state;
        _network = networkService;
        _config = config;
        _statsTracker = statsTracker;
        _weights = HeuristicWeights.Default; // TODO: load from JSON
        SimState = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);

        // Base time limit is 950ms. Scale it with ComplexityFactor (1 to 10).
        int timeLimitMs = _config.ComplexityFactor * 95;
        _searchManager = new MctsSearchManager(timeLimitMs, weights: _weights);
    }

    /// <summary>
    /// Initializes the simulation state arrays based on the received configurations.
    /// </summary>
    public void Initialize()
    {
        if (_isInitialized)
            return;

        if (_state.BoardConfig == null || _state.MatchConfig == null)
        {
            Log.Warning(
                "[GameManager] Initialize called but configs are missing. Falling back to defaults."
            );
            SimState = new SimGameState(new SimPlayer[6], new SimPom[500], new SimTerritory[1000]);
            _isInitialized = true;
            return;
        }

        int maxPlayers = _state.BoardConfig.MaxPlayers;
        int maxTerritories = _state.BoardConfig.Tiles.Count;
        int maxPoms = 0;
        foreach (var tile in _state.BoardConfig.Tiles)
        {
            if (_state.MatchConfig.Match.MaxPoms.TryGetValue(tile.Type, out int limit))
                maxPoms += limit;
            else
                maxPoms += 5;
        }

        SimState = new SimGameState(
            new SimPlayer[maxPlayers],
            new SimPom[maxPoms],
            new SimTerritory[maxTerritories]
        );

        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.TerritoryIndexMap.Clear();
        SimGameState.NeighborMap.Clear();
        SimGameState.InitializeWaterRoutes(_state.BoardConfig.WaterRoutes);
        SimGameState.TotalArenas = 0;

        int terrIdx = 0;
        foreach (var tile in _state.BoardConfig.Tiles)
        {
            SimGameState.TileTypeMap[(tile.X, tile.Y)] = tile.Type;
            SimGameState.TerrainTypeMap[(tile.X, tile.Y)] = tile.Terrain;
            if (tile.Type == TileType.ARENA)
                SimGameState.TotalArenas++;

            SimGameState.TerritoryIndexMap[(tile.X, tile.Y)] = terrIdx;
            SimState.Territories[terrIdx] = new SimTerritory
            {
                X = tile.X,
                Y = tile.Y,
                OwnerId = -1,
                TileType = tile.Type
            };
            terrIdx++;
        }
        SimState.TerritoryCount = terrIdx;

        _state.BoardConfig.TileMap.Clear();
        foreach (var tile in _state.BoardConfig.Tiles)
        {
            _state.BoardConfig.TileMap[(tile.X, tile.Y)] = tile;
        }

        _state.BoardConfig.GraphEdges.Clear();
        var directions = new (int dx, int dy)[]
        {
            (1, 0),
            (1, -1),
            (0, -1),
            (-1, 0),
            (-1, 1),
            (0, 1),
        };

        foreach (var coord in _state.BoardConfig.TileMap.Keys)
        {
            _state.BoardConfig.GraphEdges[coord] = new List<(int x, int y)>();
            foreach (var dir in directions)
            {
                var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                if (_state.BoardConfig.TileMap.ContainsKey(neighbor))
                {
                    _state.BoardConfig.GraphEdges[coord].Add(neighbor);
                }
            }
        }

        foreach (var route in _state.BoardConfig.WaterRoutes)
        {
            if (route.Count < 2) continue;
            var start = route[0];
            var end = route[^1];
            var startCord = (start.X, start.Y);
            var endCord = (end.X, end.Y);

            if (_state.BoardConfig.TileMap.ContainsKey(startCord) && _state.BoardConfig.TileMap.ContainsKey(endCord))
            {
                if (!_state.BoardConfig.GraphEdges.ContainsKey(startCord))
                    _state.BoardConfig.GraphEdges[startCord] = new List<(int x, int y)>();
                if (!_state.BoardConfig.GraphEdges.ContainsKey(endCord))
                    _state.BoardConfig.GraphEdges[endCord] = new List<(int x, int y)>();

                _state.BoardConfig.GraphEdges[startCord].Add(endCord);
                _state.BoardConfig.GraphEdges[endCord].Add(startCord);
            }
        }

        // Initialize NeighborMap AFTER GraphEdges are calculated
        foreach (var kvp in _state.BoardConfig.GraphEdges)
        {
            SimGameState.NeighborMap[(kvp.Key.x, kvp.Key.y)] = kvp.Value.Select(v => (v.x, v.y)).ToArray();
        }

        SimGameState.DistToArenaMap.Clear();
        var queue = new Queue<(int x, int y)>();
        foreach (var kvp in SimGameState.TileTypeMap)
        {
            if (kvp.Value == TileType.ARENA)
            {
                queue.Enqueue((kvp.Key.X, kvp.Key.Y));
                SimGameState.DistToArenaMap[(kvp.Key.X, kvp.Key.Y)] = 0;
            }
        }

        while (queue.Count > 0)
        {
            var curr = queue.Dequeue();
            int currDist = SimGameState.DistToArenaMap[curr];

            if (SimGameState.NeighborMap.TryGetValue(curr, out var neighbors))
            {
                foreach (var n in neighbors)
                {
                    if (!SimGameState.DistToArenaMap.ContainsKey(n))
                    {
                        SimGameState.DistToArenaMap[n] = currDist + 1;
                        queue.Enqueue(n);
                    }
                }
            }
        }

        _isInitialized = true;
    }

    /// <summary>
    /// Handles incoming messages when the client is in the game state.
    /// </summary>
    /// <param name="type">The received message type.</param>
    /// <param name="payload">The message payload.</param>
    public async Task HandleMessageAsync(MessageType type, object payload)
    {
        if (!_isInitialized)
            Initialize();

        switch (type, payload)
        {
            case (MessageType.PLAYER_INFO, PlayerInfoData playerInfo):
                SimState.ApplyPlayerInfo(playerInfo, Mapper);
                break;
            case (MessageType.GAMESTATE, GameStateData gameState):
                if (_state.PlayerId.HasValue)
                {
                    SimState.ApplyGameState(gameState, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                    Log.Debug(SimState.GetValueExplanationTable(_weights));
                }
                break;
            case (MessageType.PHASE_START, PhaseStartData phaseStart):
                _statsTracker.RecordPhaseStart(phaseStart);

                SimState.ApplyPhaseStart(phaseStart);
                if (phaseStart.Phase == PhaseType.PLACEMENT_PHASE ||
                    phaseStart.Phase == PhaseType.MOVEMENT_PHASE ||
                    phaseStart.Phase == PhaseType.FIGHT_PHASE)
                {
                    if (_state.PlayerId.HasValue)
                    {
                        List<MCTS.Action> actions = new();
                        if (_config.RandomMode)
                        {
                            Log.Info($"[Game] {phaseStart.Phase} started. Executing random moves...");
                            var simState = SimState; // copy struct
                            var rnd = new Random();
                            int maxActions = phaseStart.Phase == PhaseType.PLACEMENT_PHASE ? 1 : 3;

                            for (int i = 0; i < maxActions; i++)
                            {
                                bool hasAction = false;
                                MCTS.Action action = default;

                                switch (phaseStart.Phase)
                                {
                                    case PhaseType.PLACEMENT_PHASE:
                                        hasAction = simState.TryGetRandomPlacementAction(
                                            Mapper.GetOrAdd(_state.PlayerId.Value),
                                            _state.MatchConfig!,
                                            rnd,
                                            out action
                                        );
                                        break;
                                    case PhaseType.MOVEMENT_PHASE:
                                        hasAction = simState.TryGetRandomMovementAction(
                                            Mapper.GetOrAdd(_state.PlayerId.Value),
                                            _state.MatchConfig!,
                                            _state.BoardConfig!,
                                            rnd,
                                            out action
                                        );
                                        break;
                                    case PhaseType.FIGHT_PHASE:
                                        hasAction = simState.TryGetRandomFightAction(
                                            Mapper.GetOrAdd(_state.PlayerId.Value),
                                            rnd,
                                            out action
                                        );
                                        break;
                                }

                                if (hasAction)
                                {
                                    actions.Add(action);
                                    simState.ApplyAction(Mapper.GetOrAdd(_state.PlayerId.Value), ref action, _state.MatchConfig!, rnd);
                                }
                                else
                                    break; // No more valid random actions
                            }

                            await Task.Delay(300);
                        }
                        else
                        {
                            Log.Info($"[Game] {phaseStart.Phase} started. Executing MCTS search...");
                            int baseTimeLimitMs = _config.ComplexityFactor * 95;
                            long currentTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            long remainingTimeMs = phaseStart.ActionEnd - currentTimeMs;
                            int actualTimeLimitMs = (int)Math.Min(baseTimeLimitMs, Math.Max(0, remainingTimeMs - 500));
                            _searchManager.SetTimeLimitMs(actualTimeLimitMs);

                            var (mctsActions, stats) = _searchManager.Search(
                                ref SimState,
                                Mapper.GetOrAdd(_state.PlayerId.Value),
                                _state.MatchConfig!,
                                _state.BoardConfig!
                            );
                            actions = mctsActions;
                            _gameStats.Add(stats);
                        }

                        var payloadData = MCTS.Action.AggregateToPayload(actions, phaseStart.Phase, in SimState, Mapper);

                        if (payloadData != null)
                        {
                            Log.Debug($"[Game] Sending action payload for {phaseStart.Phase}...");
                            await _network.SendMessageAsync(payloadData);
                        }
                    }
                }
                break;
            case (MessageType.SUPPLY_UPDATE, SupplyUpdateData supplyUpdate):
                _statsTracker.RecordSupplyUpdate(supplyUpdate, _state.PlayerId);

                if (_state.PlayerId.HasValue)
                    SimState.ApplySupplyUpdate(supplyUpdate, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                break;
            case (MessageType.PLACE_UPDATE, PlaceUpdateData placeUpdate):
                _statsTracker.RecordPlaceUpdate(placeUpdate, _state.PlayerId, SimState, Mapper);

                if (_state.PlayerId.HasValue)
                    SimState.ApplyPlaceUpdate(placeUpdate, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                break;
            case (MessageType.MOVE_UPDATE, MoveUpdateData moveUpdate):
                if (_state.PlayerId.HasValue)
                    SimState.ApplyMoveUpdate(moveUpdate, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                break;
            case (MessageType.FIGHT_UPDATE, FightUpdateData fightUpdate):
                _statsTracker.RecordFightUpdate(fightUpdate, _state.PlayerId, SimState, Mapper);

                SimState.ApplyFightUpdate(fightUpdate, Mapper);
                break;
            case (MessageType.END_MESSAGE, EndMessageData endMessage):
                _statsTracker.RecordEndMessage(endMessage, _state.PlayerId, SimState, Mapper);

                SimState.ApplyEndMessage(endMessage, Mapper);
                break;
            case (MessageType.PAUSED, PausedData pausedData):
                IsPaused = pausedData.Paused;
                if (IsPaused)
                    Log.Info("[Game] Game paused.");
                else
                    Log.Info("[Game] Game resumed.");
                break;
            case (MessageType.ERROR, ErrorData errorData):
                Log.Error($"[Game] Received server error: {errorData.Code} - {errorData.Reason}");
                break;
            default:
                Log.Warning($"Unhandled message type: {type}");
                break;
        }

    }

    /// <summary>
    /// Resets the game manager state.
    /// </summary>
    public void Reset()
    {
        _isInitialized = false;
        IsPaused = false;
        _gameStats.Clear();
        Initialize();
    }

    /// <summary>
    /// Completes tracking of stats before saving them.
    /// </summary>
    public void CompleteStats() =>
        _statsTracker.RecordMatchStats(
            _gameStats,
            JsonSerializer.Serialize(_weights),
            _state.MatchConfig,
            _state.Players,
            _state.PlayerId
        );

    /// <summary>
    /// Saves the accumulated MCTS statistics to a CSV file.
    /// </summary>
    public void SaveStatistics()
    {
        try
        {
            if (_gameStats.Count == 0)
                return;

            string dir = Path.Combine(Directory.GetCurrentDirectory(), "stats");
            Directory.CreateDirectory(dir);

            string filename = $"mcts_stats_C{_config.ComplexityFactor}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            string path = Path.Combine(dir, filename);

            using var writer = new StreamWriter(path);
            writer.WriteLine("Round,Phase,TimeTakenMs,Threads,Iterations,MaxDepth,NodesCreated,BestValue");
            foreach (var stat in _gameStats)
            {
                writer.WriteLine(
                    $"{stat.Round},{stat.Phase},{stat.TimeTakenMs.ToString(System.Globalization.CultureInfo.InvariantCulture)},{stat.Threads},{stat.Iterations},{stat.MaxDepth},{stat.NodesCreated},{stat.BestValue.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
                );
            }
            Log.Info($"[GameManager] MCTS statistics saved to {path}");
        }
        catch (Exception ex)
        {
            Log.Warning($"[GameManager] Failed to save statistics: {ex.Message}");
        }
    }
}
