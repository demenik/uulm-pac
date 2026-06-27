using PomomonAI.Configuration;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.MCTS;

/// <summary>
/// Provides logic to simulate random playouts (rollouts) to estimate the value of a state.
/// </summary>
public static class MctsSimulator
{
    const int MaxActionsPerPlayer = 5;

    /// <summary>
    /// Runs a random playout from the given state up to a maximum depth and evaluates the final state.
    /// </summary>
    /// <param name="state">The starting game state (will be mutated).</param>
    /// <param name="matchConfig">The match configuration.</param>
    /// <param name="boardConfig">The board configuration.</param>
    /// <param name="maxDepth">The maximum number of actions to simulate.</param>
    /// <param name="random">Random number generator.</param>
    /// <param name="weights">The heuristic weights used to evaluate the final state.</param>
    /// <returns>The computed heuristic value of the final state.</returns>
    public static double RunRollout(
        ref SimGameState state,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        int maxDepth,
        Random random,
        HeuristicWeights weights
    )
    {
        int numPlayers = 1 + state.EnemyCount;
        Span<short> playerIds = stackalloc short[numPlayers];

        for (int depth = 0; depth < maxDepth; depth++)
        {
            playerIds[0] = state.Player.PlayerId;
            for (int i = 0; i < state.EnemyCount; i++)
            {
                playerIds[i + 1] = state.Enemies[i].PlayerId;
            }

            for (int i = numPlayers - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var temp = playerIds[i];
                playerIds[i] = playerIds[j];
                playerIds[j] = temp;
            }

            for (int i = 0; i < numPlayers; i++)
            {
                short pId = playerIds[i];
                for (int a = 0; a < MaxActionsPerPlayer; a++)
                {
                    if (
                        TryGetRandomActionForPhase(
                            ref state,
                            pId,
                            matchConfig,
                            boardConfig,
                            random,
                            out var action
                        )
                    )
                    {
                        state.ApplyAction(pId, ref action, matchConfig, random);
                    }
                    else
                        break;
                }
            }

            state.AdvancePhase(matchConfig, random);
        }

        return state.ComputeValue(weights, matchConfig);
    }

    private static bool TryGetRandomActionForPhase(
        ref SimGameState state,
        short pId,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        Random random,
        out Action action
    )
    {
        action = default;

        bool passed = state.Player.PlayerId == pId ? state.Player.PassedThisPhase : false;
        if (!passed)
        {
            for (int i = 0; i < state.EnemyCount; i++)
            {
                if (state.Enemies[i].PlayerId == pId)
                {
                    passed = state.Enemies[i].PassedThisPhase;
                    break;
                }
            }
        }
        if (passed)
            return false;

        return state.CurrentPhase switch
        {
            PhaseType.PLACEMENT_PHASE => state.TryGetRandomPlacementAction(
                pId,
                matchConfig,
                random,
                out action
            ),
            PhaseType.MOVEMENT_PHASE => state.TryGetRandomMovementAction(
                pId,
                matchConfig,
                boardConfig,
                random,
                out action
            ),
            PhaseType.FIGHT_PHASE => state.TryGetRandomFightAction(pId, random, out action),
            _ => false,
        };
    }
}
