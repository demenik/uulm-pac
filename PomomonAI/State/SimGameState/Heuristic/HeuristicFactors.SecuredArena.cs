using PomomonAI.Configuration;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private readonly void CalculateSecuredArenas(
        ref PlayerFactors myFactors,
        Span<PlayerFactors> enemyFactors,
        HeuristicWeights w,
        Span<bool> isArenaSecured
    )
    {
        short aiPlayerId = Player.PlayerId;

        for (int i = 0; i < SimGameState.TotalArenas; i++)
        {
            int terrIdx = SimGameState.ArenaIndices[i];
            ref var arena = ref Territories[terrIdx];

            if (arena.OwnerId == -1)
                continue;

            short ownerId = arena.OwnerId;
            bool isSecured = true;

            // Check if any enemy pom is within the secured radius
            for (int p = 0; p < PomCount; p++)
            {
                if (Poms[p].OwnerId != ownerId)
                {
                    int dist = HexDistance((arena.X, arena.Y), (Poms[p].X, Poms[p].Y));
                    if (dist <= w.SecuredArenaRadius)
                    {
                        isSecured = false;
                        break;
                    }
                }
            }

            if (isSecured)
            {
                isArenaSecured[terrIdx] = true;
                if (ownerId == aiPlayerId)
                {
                    myFactors.SecuredArenas++;
                }
                else
                {
                    int idx = GetEnemyIndex(ownerId);
                    if (idx != -1)
                        enemyFactors[idx].SecuredArenas++;
                }
            }
        }
    }
}
