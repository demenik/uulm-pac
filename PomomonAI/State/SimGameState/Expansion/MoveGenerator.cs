using PomomonAI.MCTS;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Generates possible actions for the given state and player into the provided buffer.
    /// Returns the number of actions generated.
    /// </summary>
    public int GetPossibleMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer
    )
    {
        int count = 0;

        bool passed = Player.PlayerId == playerId ? Player.PassedThisPhase : false;
        if (!passed)
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                if (Enemies[i].PlayerId == playerId)
                {
                    passed = Enemies[i].PassedThisPhase;
                    break;
                }
            }
        }

        if (passed)
            return 0;

        if (buffer.Length > 0)
            buffer[count++] = new Action { Type = ActionType.None };

        switch (CurrentPhase)
        {
            case PhaseType.PLACEMENT_PHASE:
                GeneratePlacementMoves(playerId, config, buffer, ref count);
                break;
            case PhaseType.MOVEMENT_PHASE:
                GenerateMovementMoves(playerId, config, buffer, ref count);
                break;
            case PhaseType.FIGHT_PHASE:
                GenerateFightMoves(playerId, config, buffer, ref count);
                break;
        }

        return count;
    }
}
