using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Applies the Team-Z logic at the end of the movement phase.
    /// Team-Z visits the territories with the most Poms and abducts a percentage of them.
    /// </summary>
    /// <param name="config">The match configuration containing Team-Z rules.</param>
    private void ApplyTeamZPhase(MatchConfig config)
    {
        if (config.BlastOffRound <= 0 || CurrentRound < config.BlastOffRound)
            return;

        int maxPoms = 0;

        Span<int> pomsPerTerritory = stackalloc int[TerritoryCount];
        for (int i = 0; i < PomCount; i++)
        {
            if (TerritoryIndexMap.TryGetValue((Poms[i].X, Poms[i].Y), out int tIdx))
            {
                int count = ++pomsPerTerritory[tIdx];
                if (count > maxPoms)
                    maxPoms = count;
            }
        }

        if (maxPoms == 0)
            return;

        float factor = config.KidnappingFactor;
        int numPlayers = EnemyCount + 1;

        Span<int> fireCount = stackalloc int[numPlayers];
        Span<int> waterCount = stackalloc int[numPlayers];
        Span<int> plantCount = stackalloc int[numPlayers];
        Span<int> removeFire = stackalloc int[numPlayers];
        Span<int> removeWater = stackalloc int[numPlayers];
        Span<int> removePlant = stackalloc int[numPlayers];

        for (int tIdx = 0; tIdx < TerritoryCount; tIdx++)
        {
            if (pomsPerTerritory[tIdx] != maxPoms)
                continue;

            ref var t = ref Territories[tIdx];
            short ownerId = t.OwnerId;

            fireCount.Clear();
            waterCount.Clear();
            plantCount.Clear();

            // Count Poms by type for each player on this territory
            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].X == t.X && Poms[i].Y == t.Y)
                {
                    int pIdx = -1;
                    if (Poms[i].OwnerId == Player.PlayerId)
                        pIdx = 0;
                    else
                    {
                        for (int e = 0; e < EnemyCount; e++)
                        {
                            if (Enemies[e].PlayerId == Poms[i].OwnerId)
                            {
                                pIdx = e + 1;
                                break;
                            }
                        }
                    }

                    if (pIdx != -1)
                    {
                        var type = Poms[i].Type;
                        switch (type)
                        {
                            case PomType.FIRE:
                                fireCount[pIdx]++;
                                break;
                            case PomType.WATER:
                                waterCount[pIdx]++;
                                break;
                            case PomType.PLANT:
                                plantCount[pIdx]++;
                                break;
                        }
                    }
                }
            }

            removeFire.Clear();
            removeWater.Clear();
            removePlant.Clear();

            for (int pIdx = 0; pIdx < numPlayers; pIdx++)
            {
                short pid = pIdx == 0 ? Player.PlayerId : Enemies[pIdx - 1].PlayerId;

                // if territory is owned by someone only that someone gets abducted
                if (ownerId != -1 && ownerId != pid)
                    continue;

                removeFire[pIdx] = (int)(fireCount[pIdx] * factor);
                removeWater[pIdx] = (int)(waterCount[pIdx] * factor);
                removePlant[pIdx] = (int)(plantCount[pIdx] * factor);
            }

            for (int i = PomCount - 1; i >= 0; i--)
            {
                if (Poms[i].X == t.X && Poms[i].Y == t.Y)
                {
                    int pIdx = -1;
                    if (Poms[i].OwnerId == Player.PlayerId)
                        pIdx = 0;
                    else
                    {
                        for (int e = 0; e < EnemyCount; e++)
                        {
                            if (Enemies[e].PlayerId == Poms[i].OwnerId)
                            {
                                pIdx = e + 1;
                                break;
                            }
                        }
                    }

                    if (pIdx != -1)
                    {
                        var type = Poms[i].Type;
                        if (type == PomType.FIRE && removeFire[pIdx] > 0)
                        {
                            removeFire[pIdx]--;
                            RemovePomAt(i);
                        }
                        else if (type == PomType.WATER && removeWater[pIdx] > 0)
                        {
                            removeWater[pIdx]--;
                            RemovePomAt(i);
                        }
                        else if (type == PomType.PLANT && removePlant[pIdx] > 0)
                        {
                            removePlant[pIdx]--;
                            RemovePomAt(i);
                        }
                    }
                }
            }
        }
    }
}
