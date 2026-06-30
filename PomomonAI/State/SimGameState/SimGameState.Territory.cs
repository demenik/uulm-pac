using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Updates territory ownership dynamically based on Pom counts. Used internally by MCTS. </summary>
    public void UpdateTerritoryOwnership(int x, int y, MatchConfig config)
    {
        if (!TerritoryIndexMap.TryGetValue((x, y), out int terrIndex))
            return;

        ref var t = ref Territories[terrIndex];

        Span<int> pomCounts = stackalloc int[EnemyCount + 1];

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].X == x && Poms[i].Y == y)
            {
                if (Poms[i].OwnerId == Player.PlayerId)
                    pomCounts[0]++;
                else
                {
                    for (int e = 0; e < EnemyCount; e++)
                    {
                        if (Poms[i].OwnerId == Enemies[e].PlayerId)
                        {
                            pomCounts[e + 1]++;
                            break;
                        }
                    }
                }
            }
        }

        int requiredPoms = config.Match.PomsToCaptureTile.GetValueOrDefault(t.TileType, 999);

        int maxPoms = 0;
        int maxPlayerIdx = -1;
        bool tie = false;

        for (int i = 0; i < pomCounts.Length; i++)
        {
            if (pomCounts[i] > maxPoms)
            {
                maxPoms = pomCounts[i];
                maxPlayerIdx = i;
                tie = false;
            }
            else if (pomCounts[i] == maxPoms && maxPoms > 0)
            {
                tie = true;
            }
        }

        if (!tie && maxPoms >= requiredPoms)
        {
            short newOwner =
                maxPlayerIdx == 0 ? Player.PlayerId : Enemies[maxPlayerIdx - 1].PlayerId;
            t.OwnerId = newOwner;
        }
    }
}
