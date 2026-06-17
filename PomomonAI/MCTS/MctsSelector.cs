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
        ref MctsNode parentNode = ref tree.GetNode(parentIndex);
        int bestChildIndex = -1;
        double bestValue = double.NegativeInfinity;

        double lnParentVisits = Math.Log(parentNode.Visits > 0 ? parentNode.Visits : 1);

        int childIdx = parentNode.FirstChildIndex;
        while (childIdx != -1)
        {
            ref MctsNode childNode = ref tree.GetNode(childIdx);

            if (childNode.Visits == 0)
            {
                // Unvisited nodes have infinite UCB1 value and should be picked immediately
                return childIdx;
            }

            double exploitation = (childNode.TotalReward / childNode.Visits + 1.0) / 2.0;
            double exploration = Sqrt2 * Math.Sqrt(lnParentVisits / childNode.Visits);
            double ucb1 = exploitation + exploration;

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
