using PomomonAI.Configuration;
using PomomonAI.DUCT;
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
    private readonly DuctSearchManager _searchManager;

    /// <summary> Optimized simulation state for DUCT/MCTS. Updated alongside ClientState. </summary>
    public SimGameState SimState;

    private bool _isInitialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameManager"/> class.
    /// </summary>
    /// <param name="state">The client state.</param>
    /// <param name="networkService">The network service.</param>
    /// <param name="config">The AI configuration.</param>
    public GameManager(ClientState state, ServerConnectionService networkService, AIConfig config)
    {
        _state = state;
        _network = networkService;
        _config = config;
        SimState = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);

        // Base time limit is 950ms. Scale it with ComplexityFactor (1 to 10).
        int timeLimitMs = _config.ComplexityFactor * 95;
        _searchManager = new DuctSearchManager(timeLimitMs);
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
        int maxPoms = 1000; // theoretically there is no upper bound

        SimState = new SimGameState(
            new SimPlayer[maxPlayers],
            new SimPom[maxPoms],
            new SimTerritory[maxTerritories]
        );

        int maxX = _state.BoardConfig.Tiles.Max(t => t.X) + 1;
        int maxY = _state.BoardConfig.Tiles.Max(t => t.Y) + 1;
        SimGameState.TileTypeMap = new TileType[maxX, maxY];
        SimGameState.TerrainTypeMap = new TerrainType[maxX, maxY];
        SimGameState.TotalArenas = 0;

        foreach (var tile in _state.BoardConfig.Tiles)
        {
            SimGameState.TileTypeMap[tile.X, tile.Y] = tile.Type;
            SimGameState.TerrainTypeMap[tile.X, tile.Y] = tile.Terrain;
            if (tile.Type == TileType.ARENA)
                SimGameState.TotalArenas++;
        }

        // Build GraphEdges on the BoardConfig itself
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
            case (MessageType.GAMESTATE, GameStateData gameState):
                if (_state.PlayerId.HasValue)
                    SimState.ApplyGameState(gameState, _state.PlayerId.Value);
                break;
            case (MessageType.PHASE_START, PhaseStartData phaseStart):
                SimState.ApplyPhaseStart(phaseStart);
                if (phaseStart.Phase == PhaseType.PLACEMENT_PHASE)
                {
                    Log.Info("[Game] Placement Phase started. Preparing pom placement...");

                    var action = _searchManager.Search(ref SimState);
                    var placementData = new PomPlacementData { Placements = [] };

                    if (action.Type == ActionType.Placement)
                    {
                        placementData.Placements.Add(new PlacementEntry
                        {
                            X = action.PlaceX,
                            Y = action.PlaceY,
                            Amount = new PomAmount
                            {
                                Water = action.PlaceWaterCount,
                                Plant = action.PlacePlantCount,
                                Fire = action.PlaceFireCount
                            }
                        });
                    }

                    Log.Info($"[Game] Sending POM_PLACEMENT message with {placementData.Placements.Count} placements...");
                    await _network.SendMessageAsync(placementData);
                }
                else if (phaseStart.Phase == PhaseType.MOVEMENT_PHASE)
                {
                    Log.Info("[Game] Movement Phase started. Preparing pom movement...");

                    var action = _searchManager.Search(ref SimState);
                    var movementData = new PomMovementData { Moves = [] };

                    if (action.Type == ActionType.Movement)
                    {
                        movementData.Moves.Add(new MoveEntry
                        {
                            PomId = action.MovePomId,
                            From = new Coordinate { X = action.MoveFromX, Y = action.MoveFromY },
                            To = new Coordinate { X = action.MoveToX, Y = action.MoveToY },
                            WaterRoute = action.MoveWaterRoute
                        });
                    }

                    Log.Info($"[Game] Sending POM_MOVEMENT message with {movementData.Moves.Count} moves...");
                    await _network.SendMessageAsync(movementData);
                }
                else if (phaseStart.Phase == PhaseType.FIGHT_PHASE)
                {
                    Log.Info("[Game] Fight Phase started. Preparing pom fight attacks...");

                    var action = _searchManager.Search(ref SimState);
                    var fightData = new PomFightData { Attacks = [] };

                    if (action.Type == ActionType.Fight)
                    {
                        fightData.Attacks.Add(new FightRequestEntry
                        {
                            Target = action.FightTargetId,
                            X = action.FightX,
                            Y = action.FightY
                        });
                    }

                    Log.Info($"[Game] Sending POM_FIGHT message with {fightData.Attacks.Count} attacks...");
                    await _network.SendMessageAsync(fightData);
                }
                break;
            case (MessageType.SUPPLY_UPDATE, SupplyUpdateData supplyUpdate):
                if (_state.PlayerId.HasValue)
                    SimState.ApplySupplyUpdate(supplyUpdate, _state.PlayerId.Value);
                break;
            case (MessageType.PLACE_UPDATE, PlaceUpdateData placeUpdate):
                if (_state.PlayerId.HasValue)
                    SimState.ApplyPlaceUpdate(placeUpdate, _state.PlayerId.Value);
                break;
            case (MessageType.MOVE_UPDATE, MoveUpdateData moveUpdate):
                if (_state.PlayerId.HasValue)
                    SimState.ApplyMoveUpdate(moveUpdate, _state.PlayerId.Value);
                break;
            case (MessageType.FIGHT_UPDATE, FightUpdateData fightUpdate):
                SimState.ApplyFightUpdate(fightUpdate);
                break;
            case (MessageType.END_MESSAGE, EndMessageData endMessage):
                SimState.ApplyEndMessage(endMessage);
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
        Initialize();
    }
}
