using PomomonAI.Network;
using PomomonAI.State;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core.Game;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public class GameManager
{
    private readonly ClientState _state;
    private readonly ServerConnectionService _network;

    /// <summary> Optimized simulation state for DUCT/MCTS. Updated alongside ClientState. </summary>
    public SimGameState SimState;

    private bool _isInitialized = false;

    /// <summary> Gets or sets the match configuration used in the current game session. </summary>
    public MatchConfig MatchConfig { get; set; } = MatchConfig.Default;

    /// <summary> Gets or sets the board configuration used in the current game session. </summary>
    public BoardConfig BoardConfig { get; set; } = BoardConfig.Default;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameManager"/> class.
    /// </summary>
    /// <param name="state">The client state.</param>
    /// <param name="networkService">The network service.</param>
    public GameManager(ClientState state, ServerConnectionService networkService)
    {
        _state = state;
        _network = networkService;
        SimState = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);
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

                    var random = new Random();
                    var actions = SimState.GenerateRandomPlacementActions(
                        _state.PlayerId ?? Guid.Empty,
                        _state.MatchConfig ?? MatchConfig.Default,
                        random
                    );

                    var placementData = new PomPlacementData
                    {
                        Placements = new List<PlacementEntry>()
                    };

                    foreach (var action in actions)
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
