using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.DUCT;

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
    /// <param name="playerId">The ID of the player running the simulation.</param>
    /// <param name="matchConfig">The match configuration.</param>
    /// <param name="boardConfig">The board configuration.</param>
    /// <param name="maxDepth">The maximum number of actions to simulate.</param>
    /// <param name="random">Random number generator.</param>
    /// <returns>The computed heuristic value of the final state.</returns>
    public static double RunRollout(
        ref SimGameState state,
        Guid playerId,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        int maxDepth,
        Random random
    )
    {
        for (int depth = 0; depth < maxDepth; depth++)
        {
            // Player takes multiple actions if possible
            for (int a = 0; a < MaxActionsPerPlayer; a++)
            {
                if (
                    TryGetRandomActionForPhase(
                        ref state,
                        state.Player.PlayerId,
                        matchConfig,
                        boardConfig,
                        random,
                        out var playerAction
                    )
                )
                {
                    state.ApplyAction(state.Player.PlayerId, ref playerAction, matchConfig);
                }
                else
                    break;
            }

            // Enemies take multiple actions if possible
            for (int i = 0; i < state.EnemyCount; i++)
            {
                for (int a = 0; a < MaxActionsPerPlayer; a++)
                {
                    if (
                        TryGetRandomActionForPhase(
                            ref state,
                            state.Enemies[i].PlayerId,
                            matchConfig,
                            boardConfig,
                            random,
                            out var enemyAction
                        )
                    )
                    {
                        state.ApplyAction(state.Enemies[i].PlayerId, ref enemyAction, matchConfig);
                    }
                    else
                        break;
                }
            }

            state.AdvancePhase(matchConfig);
        }

        return state.ComputeValue();
    }

    private static bool TryGetRandomActionForPhase(
        ref SimGameState state,
        Guid pId,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        Random random,
        out Action action
    )
    {
        action = default;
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
