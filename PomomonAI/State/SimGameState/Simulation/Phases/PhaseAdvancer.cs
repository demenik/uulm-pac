using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Advances the game phase to the next logical phase in MCTS Rollout.
    /// Handles Supply and End phase mechanics automatically.
    /// </summary>
    /// <param name="config">The match configuration.</param>
    /// <param name="random">The random number generator to use.</param>
    public void AdvancePhase(MatchConfig config, Random random)
    {
        for (int i = 0; i < PomCount; i++)
            Poms[i].ActedThisPhase = false;

        Player.PassedThisPhase = false;
        for (int i = 0; i < EnemyCount; i++)
            Enemies[i].PassedThisPhase = false;

        Player.PaidWaterRoutes0 = 0;
        Player.PaidWaterRoutes1 = 0;
        for (int i = 0; i < EnemyCount; i++)
        {
            Enemies[i].PaidWaterRoutes0 = 0;
            Enemies[i].PaidWaterRoutes1 = 0;
        }

        switch (CurrentPhase)
        {
            case PhaseType.SUPPLY_PHASE:
                CurrentPhase = PhaseType.PLACEMENT_PHASE;
                break;
            case PhaseType.PLACEMENT_PHASE:
                CurrentPhase = PhaseType.MOVEMENT_PHASE;
                break;
            case PhaseType.MOVEMENT_PHASE:
                ApplyTeamZPhase(config);
                CurrentPhase = PhaseType.FIGHT_PHASE;
                break;
            case PhaseType.FIGHT_PHASE:
                CurrentPhase = PhaseType.END_PHASE;
                ApplyEndPhase(config, random);
                break;
            case PhaseType.END_PHASE:
                CurrentPhase = PhaseType.SUPPLY_PHASE;
                CurrentRound++;
                ApplySupplyPhase(config, random);
                break;
        }
    }
}
