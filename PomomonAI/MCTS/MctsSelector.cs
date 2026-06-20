namespace PomomonAI.MCTS;

/// <summary>
/// Handles the selection phase of the MCTS algorithm.
/// </summary>
public static class MctsSelector
{
    private const double Sqrt2 = 1.41421356237; // sqrt(2)

    /// <summary>
    /// Selects the best child node using the UCB1 formula.
    /// Returns the index of the selected child.
    /// </summary>
    public static int SelectChild(MctsTree tree, int parentIndex)
    {
        var nodes = tree.Nodes;
        ref MctsNode parentNode = ref nodes[parentIndex];
        int bestChildIndex = -1;
        double bestValue = double.NegativeInfinity;

        double explorationBase = Sqrt2 * Math.Sqrt(Math.Log(parentNode.Visits > 0 ? parentNode.Visits : 1));

        int childIdx = parentNode.FirstChildIndex;
        while ((uint)childIdx < (uint)nodes.Length)
        {
            ref MctsNode childNode = ref nodes[childIdx];
            int visits = childNode.Visits;

            if (visits == 0)
            {
                // Unvisited nodes have infinite UCB1 value and should be picked immediately
                return childIdx;
            }

            double exploitation = (childNode.TotalReward / visits + 1.0) * 0.5;
            double ucb1 = exploitation + (explorationBase / Math.Sqrt(visits));

            if (ucb1 > bestValue)
            {
                bestValue = ucb1;
                bestChildIndex = childIdx;
            }

            childIdx = childNode.NextSiblingIndex;
        }

        return bestChildIndex;
    }
}
