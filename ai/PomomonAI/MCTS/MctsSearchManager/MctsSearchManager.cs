using System.Diagnostics;
using PomomonAI.State;
using PomomonAI.Configuration;

namespace PomomonAI.MCTS;

/// <summary>
/// Manages the MCTS/DUCT execution, handling the 950ms time constraint using batch-checking,
/// and orchestrates root parallelization across multiple threads.
/// </summary>
public partial class MctsSearchManager
{
    /// <summary>
    /// If false, detailed MCTS round statistics are suppressed.
    /// </summary>
    public static bool EnableLogging { get; set; } = true;

    private long _timeLimitTicks;
    private readonly int _batchSize;
    private readonly MctsTree[] _trees;

    private SimGameState[]? _threadRootStates;
    private SimGameState[]? _threadScratchStates;
    private Action[][]? _threadActionLookupTables;
    private int[]? _threadActionCounts;
    private Random[]? _threadRandoms;

    private readonly int? _seed;

    /// <summary>
    /// The currently active heuristic weights for this search instance.
    /// </summary>
    public HeuristicWeights ActiveWeights { get; set; }

    /// <summary>
    /// Initializes a new instance of the MctsSearchManager, pre-allocating MCTS trees for each thread.
    /// </summary>
    /// <param name="timeLimitMs">Maximum computation time in milliseconds (e.g., 950).</param>
    /// <param name="batchSize">How many iterations to run before checking the stopwatch.</param>
    /// <param name="threadCount">The number of threads to use for root parallelization. Defaults to Environment.ProcessorCount if null.</param>
    /// <param name="maxNodesPerTree">The maximum number of nodes allocated for each thread's MCTS tree.</param>
    /// <param name="seed">Optional seed for deterministic random number generation (used for testing).</param>
    /// <param name="weights">Optional heuristic weights. Defaults to HeuristicWeights.Default if null.</param>
    public MctsSearchManager(
        int timeLimitMs = 950,
        int batchSize = 50,
        int? threadCount = null,
        int maxNodesPerTree = 500000,
        int? seed = null,
        HeuristicWeights? weights = null
    )
    {
        ActiveWeights = weights ?? HeuristicWeights.Default;
        int actualThreadCount = threadCount ?? Environment.ProcessorCount;

        // Convert milliseconds to Stopwatch ticks
        _timeLimitTicks = timeLimitMs * Stopwatch.Frequency / 1000;
        _batchSize = batchSize;
        _seed = seed;

        _trees = new MctsTree[actualThreadCount];
        for (int i = 0; i < actualThreadCount; i++)
        {
            _trees[i] = new MctsTree(maxNodesPerTree);
        }
    }

    /// <summary>
    /// Sets the time limit for the MCTS search.
    /// </summary>
    /// <param name="timeLimitMs">Maximum computation time in milliseconds.</param>
    public void SetTimeLimitMs(int timeLimitMs) =>
        _timeLimitTicks = timeLimitMs * Stopwatch.Frequency / 1000;
}
