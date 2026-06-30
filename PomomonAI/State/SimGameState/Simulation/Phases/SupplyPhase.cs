using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private void ApplySupplyPhase(MatchConfig config, Random random)
    {
        // 1. Calculate Income
        Span<int> territories = stackalloc int[EnemyCount + 1];
        Span<int> farms = stackalloc int[EnemyCount + 1];
        territories.Clear();
        farms.Clear();

        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId != -1)
            {
                short ownerId = Territories[i].OwnerId;
                int idx = -1;
                if (ownerId == Player.PlayerId) idx = 0;
                else
                {
                    int eIdx = GetEnemyIndex(ownerId);
                    if (eIdx != -1)
                        idx = eIdx + 1;
                }

                if (idx != -1)
                {
                    territories[idx]++;
                    if (
                        TileTypeMap.TryGetValue(
                            (Territories[i].X, Territories[i].Y),
                            out var tileType
                        )
                        && tileType == TileType.BERRYFARM
                    )
                        farms[idx]++;
                }
            }
        }

        int incomeTile = config.Economy.Income.Tile;
        int incomeFarm = config.Economy.Income.FarmBonus;

        Player.OwnedBerries += territories[0] * incomeTile + farms[0] * incomeFarm;
        for (int i = 0; i < EnemyCount; i++)
        {
            Enemies[i].OwnedBerries += territories[i + 1] * incomeTile + farms[i + 1] * incomeFarm;
        }

        // 2. Reset hunger and precalculate Pom locations/owners
        Span<int> pomTerritoryIndices = stackalloc int[PomCount];
        Span<int> pomPlayerIndices = stackalloc int[PomCount];

        for (int i = 0; i < PomCount; i++)
        {
            Poms[i].Fed = false;

            if (TerritoryIndexMap.TryGetValue((Poms[i].X, Poms[i].Y), out int tIdx))
                pomTerritoryIndices[i] = tIdx;
            else
                pomTerritoryIndices[i] = -1;

            int pIdx = -1;
            if (Poms[i].OwnerId == Player.PlayerId) pIdx = 0;
            else
            {
                int eIdx = GetEnemyIndex(Poms[i].OwnerId);
                if (eIdx != -1) pIdx = eIdx + 1;
            }
            pomPlayerIndices[i] = pIdx;
        }

        // 3. Feed Poms Round-Robin per Territory
        int numPlayers = EnemyCount + 1;

        Span<int> countPerTerritory = stackalloc int[TerritoryCount];
        Span<int> offsetPerTerritory = stackalloc int[TerritoryCount];
        Span<int> activeTerritories = stackalloc int[TerritoryCount];
        Span<int> pomsByTerritory = stackalloc int[PomCount];
        Span<int> currentBucketCount = stackalloc int[TerritoryCount];

        for (int pIdx = 0; pIdx < numPlayers; pIdx++)
        {
            short pid = pIdx == 0 ? Player.PlayerId : Enemies[pIdx - 1].PlayerId;
            int berries = pIdx == 0 ? Player.OwnedBerries : Enemies[pIdx - 1].OwnedBerries;
            if (berries <= 0) continue;

            // 3.1. Count Poms per territory for this player
            countPerTerritory.Clear();
            for (int i = 0; i < PomCount; i++)
            {
                if (pomPlayerIndices[i] == pIdx)
                {
                    int tIdx = pomTerritoryIndices[i];
                    if (tIdx != -1) countPerTerritory[tIdx]++;
                }
            }

            // 3.2. Calculate offsets for buckets
            int currentOffset = 0;
            int activeTerritoryCount = 0;

            for (int t = 0; t < TerritoryCount; t++)
            {
                offsetPerTerritory[t] = currentOffset;
                currentOffset += countPerTerritory[t];

                if (countPerTerritory[t] > 0)
                {
                    activeTerritories[activeTerritoryCount++] = t;
                }
            }

            if (activeTerritoryCount == 0) continue;

            // 3.3. Bucket Pom indices
            currentBucketCount.Clear();
            for (int i = 0; i < PomCount; i++)
            {
                if (pomPlayerIndices[i] == pIdx)
                {
                    int tIdx = pomTerritoryIndices[i];
                    if (tIdx != -1)
                    {
                        int offset = offsetPerTerritory[tIdx] + currentBucketCount[tIdx];
                        pomsByTerritory[offset] = i;
                        currentBucketCount[tIdx]++;
                    }
                }
            }

            // 3.4. Shuffle active territories
            for (int i = 0; i < activeTerritoryCount; i++)
            {
                int swap = random.Next(i + 1);
                int temp = activeTerritories[i];
                activeTerritories[i] = activeTerritories[swap];
                activeTerritories[swap] = temp;
            }

            // 3.5. Round-Robin feeding
            bool fedAny = true;
            while (fedAny && berries > 0)
            {
                fedAny = false;
                for (int t = 0; t < activeTerritoryCount; t++)
                {
                    int tIdx = activeTerritories[t];
                    int count = countPerTerritory[tIdx];
                    if (count == 0) continue;

                    int pickLocalIdx = random.Next(count);
                    int offset = offsetPerTerritory[tIdx];
                    int pomIdx = pomsByTerritory[offset + pickLocalIdx];
                    ref var pom = ref Poms[pomIdx];

                    int hunger = pom.Type switch
                    {
                        PomType.WATER => HungerWater,
                        PomType.PLANT => HungerPlant,
                        PomType.FIRE => HungerFire,
                        _ => HungerWater
                    };

                    if (Territories[tIdx].TileType == TileType.ARENA)
                        hunger += ArenaExtraHunger;

                    if (berries >= hunger)
                    {
                        berries -= hunger;
                        pom.Fed = true;
                        fedAny = true;

                        // Remove from bucket by swapping with last unfed element
                        pomsByTerritory[offset + pickLocalIdx] = pomsByTerritory[offset + count - 1];
                        countPerTerritory[tIdx] = count - 1;
                    }
                }
            }

            // Write back berries
            if (pIdx == 0) Player.OwnedBerries = berries;
            else Enemies[pIdx - 1].OwnedBerries = berries;
        }
    }
}
