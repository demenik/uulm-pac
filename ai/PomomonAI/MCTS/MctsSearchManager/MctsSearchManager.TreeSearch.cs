using System.Diagnostics;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.MCTS;

public partial class MctsSearchManager
{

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
                ActiveWeights
            );

            // MCTS Backpropagation
            MctsBackpropagator.Backpropagate(tree, currentIdx, (float)value);

            iterations++;
        }

        return (iterations, maxDepth);
    }
}
