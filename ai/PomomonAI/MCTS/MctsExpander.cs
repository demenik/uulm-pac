using PomomonShared.Models;

namespace PomomonAI.MCTS;

/// <summary>
/// Handles the expansion phase of the MCTS algorithm.
/// </summary>
public static class MctsExpander
{
    private const int MAX_MOVES_PER_PHASE = 256;

    /// <summary>
    /// Expands a given leaf node by generating all possible legal moves and adding them as children.
    /// </summary>
    public static void Expand(
        MctsTree tree,
        int nodeIndex,
        ref State.SimGameState state,
        short playerId,
        MatchConfig config,
        Action[] actionLookupTable,
        ref int actionCount
    )
    {
        Span<Action> moveBuffer = stackalloc Action[MAX_MOVES_PER_PHASE];
        int generatedCount = state.GetPossibleMoves(playerId, config, moveBuffer);

        int lastChildIndex = -1;
        for (int i = 0; i < generatedCount; i++)
        {
            Action action = moveBuffer[i];

            int moveIndex = actionCount++;
            if (moveIndex < actionLookupTable.Length)
            {
                actionLookupTable[moveIndex] = action;
            }
            else
            {
                break;
            }

            int childNodeIndex = tree.AllocateNode(nodeIndex, moveIndex);
            if (childNodeIndex == -1)
                break;

            var nodes = tree.Nodes;

            if (lastChildIndex != -1)
                nodes[lastChildIndex].NextSiblingIndex = childNodeIndex;
            else
                nodes[nodeIndex].FirstChildIndex = childNodeIndex;

            lastChildIndex = childNodeIndex;
        }
    }
}
