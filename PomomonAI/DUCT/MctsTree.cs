namespace PomomonAI.DUCT;

/// <summary>
/// Manages a pre-allocated flat array of MctsNodes to avoid heap allocations during search.
/// </summary>
public class MctsTree
{
    private readonly MctsNode[] _nodes;
    private int _allocatedNodes;

    /// <summary>
    /// Initializes a new instance of the MctsTree with a specified maximum capacity.
    /// </summary>
    /// <param name="maxNodes">The maximum number of nodes that can be allocated in this tree.</param>
    public MctsTree(int maxNodes)
    {
        _nodes = new MctsNode[maxNodes];
        _allocatedNodes = 0;
    }

    /// <summary>
    /// Resets the tree allocation counter to reuse the array.
    /// </summary>
    public void Reset()
    {
        _allocatedNodes = 0;
    }

    /// <summary>
    /// Allocates a new node from the pre-allocated array.
    /// </summary>
    /// <returns>The index of the newly allocated node.</returns>
    /// <exception cref="InvalidOperationException">Thrown when max capacity is reached.</exception>
    public int AllocateNode(int parentIndex, int moveIndex)
    {
        if (_allocatedNodes >= _nodes.Length)
            return -1;

        int index = _allocatedNodes++;
        _nodes[index] = new MctsNode
        {
            ParentIndex = parentIndex,
            FirstChildIndex = -1,
            NextSiblingIndex = -1,
            MoveIndex = moveIndex,
            TotalReward = 0,
            Visits = 0,
        };

        return index;
    }

    /// <summary>
    /// Retrieves a reference to the node at the specified index.
    /// Used via ref to allow modifying the node directly in the array.
    /// </summary>
    public ref MctsNode GetNode(int index)
    {
        return ref _nodes[index];
    }

    /// <summary>
    /// Gets the total number of allocated nodes in the tree.
    /// </summary>
    public int NodeCount => _allocatedNodes;

    /// <summary>
    /// Adds a child node to a parent node, correctly linking FirstChildIndex and NextSiblingIndex.
    /// </summary>
    public void AddChild(int parentIndex, int childIndex)
    {
        ref MctsNode parent = ref GetNode(parentIndex);

        if (parent.FirstChildIndex == -1)
        {
            parent.FirstChildIndex = childIndex;
        }
        else
        {
            int currentChildIndex = parent.FirstChildIndex;
            while (true)
            {
                ref MctsNode currentChild = ref GetNode(currentChildIndex);
                if (currentChild.NextSiblingIndex == -1)
                {
                    currentChild.NextSiblingIndex = childIndex;
                    break;
                }
                currentChildIndex = currentChild.NextSiblingIndex;
            }
        }
    }
}
