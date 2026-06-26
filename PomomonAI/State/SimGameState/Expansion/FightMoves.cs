using PomomonAI.MCTS;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private void GenerateFightMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        for (int i = 0; i < PomCount; i++)
        {
            ref var myPom = ref Poms[i];
            if (myPom.OwnerId != playerId || myPom.ActedThisPhase)
                continue;

            // Only process the first Pom of our player on this tile to avoid duplicate actions
            bool tileAlreadyProcessed = false;
            for (int k = 0; k < i; k++)
            {
                if (Poms[k].OwnerId == playerId && Poms[k].X == myPom.X && Poms[k].Y == myPom.Y)
                {
                    tileAlreadyProcessed = true;
                    break;
                }
            }
            if (tileAlreadyProcessed)
                continue;

            for (int j = 0; j < PomCount; j++)
            {
                ref var enemyPom = ref Poms[j];
                if (
                    enemyPom.OwnerId != -1
                    && enemyPom.OwnerId != playerId
                    && enemyPom.X == myPom.X
                    && enemyPom.Y == myPom.Y
                )
                {
                    // Only process the first Pom of this specific enemy player on this tile
                    bool enemyAlreadyProcessed = false;
                    for (int k = 0; k < j; k++)
                    {
                        if (Poms[k].OwnerId == enemyPom.OwnerId && Poms[k].X == enemyPom.X && Poms[k].Y == enemyPom.Y)
                        {
                            enemyAlreadyProcessed = true;
                            break;
                        }
                    }
                    if (enemyAlreadyProcessed)
                        continue;

                    if (count >= buffer.Length)
                        return;

                    buffer[count++] = new Action
                    {
                        Type = ActionType.Fighting,
                        FightTargetId = enemyPom.OwnerId,
                        FightX = myPom.X,
                        FightY = myPom.Y,
                    };
                }
            }
        }
    }

    private int GetEnemyBerries(short playerId)
    {
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].PlayerId == playerId)
                return Enemies[i].OwnedBerries;
        }
        return 0;
    }
}
