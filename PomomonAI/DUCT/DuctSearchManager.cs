using System.Diagnostics;
using PomomonAI.State;

namespace PomomonAI.DUCT;

/// <summary>
/// Manages the MCTS/DUCT execution, handling the 950ms time constraint using batch-checking,
/// and orchestrates root parallelization across multiple threads.
/// </summary>
public class DuctSearchManager
{
    private readonly long _timeLimitTicks;
    private readonly int _batchSize;
    private readonly MctsTree[] _trees;

    /// <summary>
    /// Initializes a new instance of the DuctSearchManager, pre-allocating MCTS trees for each thread.
    /// </summary>
    /// <param name="timeLimitMs">Maximum computation time in milliseconds (e.g., 950).</param>
    /// <param name="batchSize">How many iterations to run before checking the stopwatch.</param>
    /// <param name="threadCount">The number of threads to use for root parallelization. Defaults to Environment.ProcessorCount if null.</param>
    /// <param name="maxNodesPerTree">The maximum number of nodes allocated for each thread's MCTS tree.</param>
    public DuctSearchManager(
        int timeLimitMs = 950,
        int batchSize = 1000,
        int? threadCount = null,
        int maxNodesPerTree = 500000
    )
    {
        int actualThreadCount = threadCount ?? Environment.ProcessorCount;

        // Convert milliseconds to Stopwatch ticks
        _timeLimitTicks = timeLimitMs * Stopwatch.Frequency / 1000;
        _batchSize = batchSize;

        _trees = new MctsTree[actualThreadCount];
        for (int i = 0; i < actualThreadCount; i++)
        {
            _trees[i] = new MctsTree(maxNodesPerTree);
        }
    }

    /// <summary>
    /// Executes the parallel DUCT search and ensures it stops strictly within the time limit.
    /// </summary>
    /// <param name="state">The current game state to search from.</param>
    /// <returns>The best action found across all threads.</returns>
    public Action Search(ref SimGameState state)
    {
        long startTicks = Stopwatch.GetTimestamp();
        Task[] tasks = new Task[_trees.Length];

        for (int i = 0; i < _trees.Length; i++)
        {
            int threadIndex = i;
            SimGameState stateCopy = state;
            tasks[i] = Task.Run(() =>
                RunSingleTreeSearch(_trees[threadIndex], stateCopy, startTicks)
            );
        }

        Task.WaitAll(tasks);

        // TODO: Aggregate visits from the root nodes of all trees to find the best MoveIndex.
        // Then, map the best MoveIndex to the actual Action.

        return new Action { ActionId = 0 };
    }

    private void RunSingleTreeSearch(MctsTree tree, SimGameState state, long startTicks)
    {
        tree.Reset();
        int iterations = 0;

        int rootIdx = tree.AllocateNode(-1, -1);

        while (true)
        {
            if (iterations > 0 && iterations % _batchSize == 0)
            {
                long currentTicks = Stopwatch.GetTimestamp();
                if (currentTicks - startTicks >= _timeLimitTicks)
                    break;
            }

            // TODO: Selection, Expansion, Simulation, Backpropagation

            iterations++;
        }
    }
}
