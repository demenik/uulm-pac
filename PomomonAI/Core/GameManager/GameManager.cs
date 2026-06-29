using PomomonAI.Configuration;
using PomomonAI.MCTS;
using PomomonAI.Network;
using PomomonAI.State;
using PomomonAI.Tools;

namespace PomomonAI.Core;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public partial class GameManager
{
    private readonly ClientState _state;
    private readonly ServerConnectionService _network;
    private readonly AIConfig _config;
    private readonly HeuristicWeightsProfiles _weights;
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
        _weights = HeuristicWeightsProfiles.LoadFromFolder(_config.WeightsFolder);
        SimState = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);

        // Base time limit is 950ms. Scale it with ComplexityFactor (1 to 10).
        int timeLimitMs = _config.ComplexityFactor * 95;
        _searchManager = new MctsSearchManager(timeLimitMs, weights: _weights.Balanced);
    }

    /// <summary>
    /// Resets the game manager state.
    /// </summary>
    public void Reset()
    {
        _isInitialized = false;
        IsPaused = false;
        Mapper.Clear();
        _gameStats.Clear();
        Initialize();
    }
}

