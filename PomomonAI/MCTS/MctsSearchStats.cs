using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.MCTS;

/// <summary>
/// Holds statistics about a single MCTS search execution.
/// </summary>
public class MctsSearchStats
{
    /// <summary> The current round number. </summary>
    public int Round { get; set; }

    /// <summary> The phase of the game where this search occurred. </summary>
    public PhaseType Phase { get; set; }

    /// <summary> Time taken for the search in milliseconds. </summary>
    public double TimeTakenMs { get; set; }

    /// <summary> Number of threads used. </summary>
    public int Threads { get; set; }

    /// <summary> Total number of iterations across all threads. </summary>
    public int Iterations { get; set; }

    /// <summary> Maximum depth reached in the tree. </summary>
    public int MaxDepth { get; set; }

    /// <summary> Total number of nodes created. </summary>
    public long NodesCreated { get; set; }

    /// <summary> The estimated best value for the selected action. </summary>
    public double BestValue { get; set; }

    /// <summary> Generates a table string for logging the search results. </summary>
    public string GetLogTable() =>
        Log.Table(
            $"MCTS Search Results (Round {Round} - {Phase})",
            new[]
            {
                "Time (ms)",
                "Threads",
                "Iterations",
                "Max Depth",
                "Nodes Created",
                "Best Value",
            },
            new[]
            {
                TimeTakenMs.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                $"{Threads}",
                $"{Iterations}",
                $"{MaxDepth}",
                $"{NodesCreated}",
                BestValue.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)
            }
        );
}
