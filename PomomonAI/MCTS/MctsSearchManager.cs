using System.Diagnostics;
using PomomonAI.State;
using PomomonShared.Models;
using PomomonAI.Tools;
using PomomonAI.Configuration;

namespace PomomonAI.MCTS;

/// <summary>
/// Manages the MCTS/DUCT execution, handling the 950ms time constraint using batch-checking,
/// and orchestrates root parallelization across multiple threads.
/// </summary>
public class MctsSearchManager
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
    private readonly object _searchLock = new object();
    private volatile bool _stopSearch;

    private readonly int? _seed;

    private readonly HeuristicWeights _weights;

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
        _weights = weights ?? HeuristicWeights.Default;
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
    public void SetTimeLimitMs(int timeLimitMs) => _timeLimitTicks = timeLimitMs * Stopwatch.Frequency / 1000;

    /// <summary>
    /// Executes the parallel DUCT search and ensures it stops strictly within the time limit.
    /// </summary>
    /// <param name="state">The current game state to search from.</param>
    /// <param name="playerId">The unique identifier of the player executing the search.</param>
    /// <param name="matchConfig">The current match configuration containing rules and costs.</param>
    /// <param name="boardConfig">The current board configuration.</param>
    /// <returns>The best action found across all threads and search statistics.</returns>
    public (List<Action> actions, MctsSearchStats stats) Search(
        ref SimGameState state,
        short playerId,
        MatchConfig matchConfig,
        BoardConfig boardConfig
    )
    {
        lock (_searchLock)
        {
            _stopSearch = false;
            long startTicks = Stopwatch.GetTimestamp();

            SimGameState.CostWater = matchConfig.Poms.TryGetValue(PomType.WATER, out var wStats) ? wStats.Cost : 2;
            SimGameState.CostPlant = matchConfig.Poms.TryGetValue(PomType.PLANT, out var pStats) ? pStats.Cost : 3;
            SimGameState.CostFire = matchConfig.Poms.TryGetValue(PomType.FIRE, out var fStats) ? fStats.Cost : 4;
            if (SimGameState.CostWater <= 0) SimGameState.CostWater = 2;
            if (SimGameState.CostPlant <= 0) SimGameState.CostPlant = 3;
            if (SimGameState.CostFire <= 0) SimGameState.CostFire = 4;
            SimGameState.WaterRouteToll = matchConfig.Economy.Cost.WaterRoutes;
            SimGameState.HungerWater = wStats?.Hunger ?? 2;
            SimGameState.HungerPlant = pStats?.Hunger ?? 2;
            SimGameState.HungerFire = fStats?.Hunger ?? 2;
            SimGameState.ArenaExtraHunger = matchConfig.Match.arenaExtraHunger;

            Task<(int iterations, int maxDepth)>[] tasks = new Task<(int iterations, int maxDepth)>[_trees.Length];

            if (
                _threadRootStates == null
                || _threadRootStates[0].Enemies.Length < state.Enemies.Length
                || _threadRootStates[0].Poms.Length < state.Poms.Length
                || _threadRootStates[0].Territories.Length < state.Territories.Length
            )
            {
                _threadRootStates = new SimGameState[_trees.Length];
                _threadScratchStates = new SimGameState[_trees.Length];
                _threadActionLookupTables = new Action[_trees.Length][];
                _threadActionCounts = new int[_trees.Length];
                _threadRandoms = new Random[_trees.Length];
                for (int i = 0; i < _trees.Length; i++)
                {
                    _threadRootStates[i] = new SimGameState(
                        new SimPlayer[state.Enemies.Length],
                        new SimPom[state.Poms.Length],
                        new SimTerritory[state.Territories.Length]
                    );
                    _threadScratchStates[i] = new SimGameState(
                        new SimPlayer[state.Enemies.Length],
                        new SimPom[state.Poms.Length],
                        new SimTerritory[state.Territories.Length]
                    );
                    _threadActionLookupTables[i] = new Action[500000];
                    if (_seed.HasValue)
                        _threadRandoms[i] = new Random(_seed.Value + i);
                    else
                        _threadRandoms[i] = new Random();
                }
            }

            var threadRootStates = _threadRootStates!;
            var threadScratchStates = _threadScratchStates!;
            var threadActionLookupTables = _threadActionLookupTables!;
            var threadActionCounts = _threadActionCounts!;
            var threadRandoms = _threadRandoms!;

            for (int i = 0; i < _trees.Length; i++)
            {
                int threadIndex = i;
                state.DeepCloneTo(ref threadRootStates[threadIndex]);
                threadActionCounts[threadIndex] = 0;
                tasks[i] = Task.Run(() =>
                    RunSingleTreeSearch(
                        _trees[threadIndex],
                        threadRootStates[threadIndex],
                        threadScratchStates[threadIndex],
                        startTicks,
                        playerId,
                        matchConfig,
                        boardConfig,
                        threadActionLookupTables[threadIndex],
                        ref threadActionCounts[threadIndex],
                        threadRandoms[threadIndex]
                    )
                );
            }

            Task.WaitAll(tasks);

            int totalIterations = 0;
            int globalMaxDepth = 0;
            long totalNodes = 0;

            for (int i = 0; i < tasks.Length; i++)
            {
                var result = tasks[i].Result;
                totalIterations += result.iterations;
                if (result.maxDepth > globalMaxDepth) globalMaxDepth = result.maxDepth;
                totalNodes += _trees[i].NodeCount;
            }

            long endTicks = Stopwatch.GetTimestamp();
            double timeTakenMs = (endTicks - startTicks) * 1000.0 / Stopwatch.Frequency;

            // Aggregate visits and values from the root nodes of all trees to find the best Action
            var rootVisits = new Dictionary<Action, int>();
            var rootValues = new Dictionary<Action, double>();
            for (int i = 0; i < _trees.Length; i++)
            {
                var tree = _trees[i];
                var lookup = threadActionLookupTables[i];
                var nodes = tree.Nodes;
                if (nodes[0].FirstChildIndex != -1)
                {
                    int childIdx = nodes[0].FirstChildIndex;
                    while (childIdx != -1)
                    {
                        var child = nodes[childIdx];
                        var action = lookup[child.MoveIndex];
                        if (rootVisits.ContainsKey(action))
                        {
                            rootVisits[action] += child.Visits;
                            rootValues[action] += child.TotalReward;
                        }
                        else
                        {
                            rootVisits[action] = child.Visits;
                            rootValues[action] = child.TotalReward;
                        }
                        childIdx = child.NextSiblingIndex;
                    }
                }
            }

            Action bestAction = new Action { Type = ActionType.None };
            int maxVisits = -1;
            foreach (var kvp in rootVisits)
            {
                if (kvp.Value > maxVisits)
                {
                    maxVisits = kvp.Value;
                    bestAction = kvp.Key;
                }
            }

            double bestActionValue = maxVisits > 0 ? (rootValues[bestAction] / maxVisits) : 0.0;

            // PV Extraction
            List<Action> pv = new List<Action>();
            if (bestAction.Type != ActionType.None)
            {
                MctsTree? bestTree = null;
                int bestTreeVisits = -1;
                Action[]? bestLookup = null;

                for (int i = 0; i < _trees.Length; i++)
                {
                    var tree = _trees[i];
                    var lookup = threadActionLookupTables[i];
                    var nodes = tree.Nodes;
                    if (nodes[0].FirstChildIndex != -1)
                    {
                        int childIdx = nodes[0].FirstChildIndex;
                        while (childIdx != -1)
                        {
                            var child = nodes[childIdx];
                            var action = lookup[child.MoveIndex];
                            if (action.Equals(bestAction) && child.Visits > bestTreeVisits)
                            {
                                bestTreeVisits = child.Visits;
                                bestTree = tree;
                                bestLookup = lookup;
                            }
                            childIdx = child.NextSiblingIndex;
                        }
                    }
                }

                if (bestTree != null && bestLookup != null)
                {
                    int currentIdx = 0; // Root
                    while (true)
                    {
                        var nodes = bestTree.Nodes;
                        int childIdx = nodes[currentIdx].FirstChildIndex;
                        if (childIdx == -1)
                            break;

                        int bestChild = -1;
                        int highestVisits = -1;

                        while (childIdx != -1)
                        {
                            if (nodes[childIdx].Visits > highestVisits)
                            {
                                highestVisits = nodes[childIdx].Visits;
                                bestChild = childIdx;
                            }
                            childIdx = nodes[childIdx].NextSiblingIndex;
                        }

                        if (bestChild != -1 && highestVisits > 0)
                        {
                            var action = bestLookup[nodes[bestChild].MoveIndex];
                            if (action.Type == ActionType.None)
                                break;
                            pv.Add(action);
                            currentIdx = bestChild;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
            }

            var stats = new MctsSearchStats
            {
                Round = state.CurrentRound,
                Phase = state.CurrentPhase,
                TimeTakenMs = timeTakenMs,
                Threads = _trees.Length,
                Iterations = totalIterations,
                MaxDepth = globalMaxDepth,
                NodesCreated = totalNodes,
                BestValue = bestActionValue
            };
            if (EnableLogging)
                Log.Info(stats.GetLogTable());

            return (pv, stats);
        }
    }

    private (int iterations, int maxDepth) RunSingleTreeSearch(
        MctsTree tree,
        SimGameState rootState,
        SimGameState scratchState,
        long startTicks,
        short playerId,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        Action[] actionLookupTable,
        ref int actionCount,
        Random random
    )
    {
        tree.Reset();
        int iterations = 0;
        int maxDepth = 0;

        int rootIdx = tree.AllocateNode(-1, -1);
        if (rootIdx == -1)
            return (0, 0);

        while (true)
        {
            if (_stopSearch)
                break;

            if (iterations > 0 && iterations % _batchSize == 0)
            {
                long currentTicks = Stopwatch.GetTimestamp();
                if (currentTicks - startTicks >= _timeLimitTicks)
                {
                    _stopSearch = true;
                    break;
                }
            }

            rootState.DeepCloneTo(ref scratchState);

            // MCTS Selection
            int currentIdx = rootIdx;
            int currentDepth = 0;
            var nodes = tree.Nodes;

            while (nodes[currentIdx].FirstChildIndex != -1)
            {
                int nextIdx = MctsSelector.SelectChild(tree, currentIdx);
                var move = actionLookupTable[nodes[nextIdx].MoveIndex];
                scratchState.ApplyAction(playerId, ref move, matchConfig, random);
                currentIdx = nextIdx;
                currentDepth++;

                if (nodes[currentIdx].Visits == 0)
                    break;
            }

            // Expansion
            if (nodes[currentIdx].FirstChildIndex == -1 && (nodes[currentIdx].Visits > 0 || currentIdx == rootIdx))
            {
                MctsExpander.Expand(tree, currentIdx, ref scratchState, playerId, matchConfig, actionLookupTable, ref actionCount);
                if (nodes[currentIdx].FirstChildIndex != -1)
                {
                    currentIdx = nodes[currentIdx].FirstChildIndex;
                    var move = actionLookupTable[nodes[currentIdx].MoveIndex];
                    scratchState.ApplyAction(playerId, ref move, matchConfig, random);
                    currentDepth++;
                }
            }

            if (currentDepth > maxDepth) maxDepth = currentDepth;

            // Simulation
            double value = MctsSimulator.RunRollout(
                ref scratchState,
                matchConfig,
                boardConfig,
                50,
                random,
                _weights
            );

            // MCTS Backpropagation
            MctsBackpropagator.Backpropagate(tree, currentIdx, (float)value);

            iterations++;
        }

        return (iterations, maxDepth);
    }
}
