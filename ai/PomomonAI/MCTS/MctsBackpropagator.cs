namespace PomomonAI.MCTS;

/// <summary>
/// Handles the backpropagation phase of the MCTS algorithm.
/// </summary>
public static class MctsBackpropagator
{
    /// <summary>
    /// Propagates the simulation result up the tree from the leaf node to the root.
    /// Updates the Visits and TotalReward of each node on the path.
    /// </summary>
    /// <param name="tree">The MCTS tree array.</param>
    /// <param name="leafIndex">The index of the expanded/selected leaf node.</param>
    /// <param name="reward">The calculated reward from the simulation rollout.</param>
    public static void Backpropagate(MctsTree tree, int leafIndex, float reward)
    {
        int currentIndex = leafIndex;
        var nodes = tree.Nodes;

        while ((uint)currentIndex < (uint)nodes.Length)
        {
            ref MctsNode node = ref nodes[currentIndex];
            node.Visits++;
            node.TotalReward += reward;

            currentIndex = node.ParentIndex;
        }
    }
}
