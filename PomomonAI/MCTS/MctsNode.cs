namespace PomomonAI.MCTS;

/// <summary>
/// Represents a node in the MCTS tree.
/// To be used within a flat array for zero-allocation tree traversal.
/// </summary>
public struct MctsNode
{
    /// <summary>
    /// The index of the parent node in the array. -1 if this is the root.
    /// </summary>
    public int ParentIndex;

    /// <summary>
    /// The index of the first child node in the array. -1 if it has no children.
    /// </summary>
    public int FirstChildIndex;

    /// <summary>
    /// The index of the next sibling node in the array. -1 if there are no more siblings.
    /// </summary>
    public int NextSiblingIndex;

    /// <summary>
    /// The index of the move that led to this node.
    /// </summary>
    public int MoveIndex;

    /// <summary>
    /// The accumulated reward from all simulations passing through this node.
    /// </summary>
    public float TotalReward;

    /// <summary>
    /// The total number of times this node has been visited during the search.
    /// </summary>
    public int Visits;
}
