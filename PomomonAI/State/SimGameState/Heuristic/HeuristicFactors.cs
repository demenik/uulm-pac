using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private readonly void CalculateTerritoryFactors(ref PlayerFactors myFactors, Span<PlayerFactors> enemyFactors)
    {
        short aiPlayerId = Player.PlayerId;

        for (int i = 0; i < TerritoryCount; i++)
        {
            ref var t = ref Territories[i];
            if (t.OwnerId == -1) continue;
            var type = t.TileType;

            if (t.OwnerId == aiPlayerId)
            {
                switch (type)
                {
                    case TileType.ARENA: myFactors.Arenas++; break;
                    case TileType.BERRYFARM: myFactors.Farms++; break;
                    case TileType.NORMAL:
                    case TileType.STARTFIELD:
                        myFactors.Tiles++;
                        break;
                }
            }
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Enemies[e].PlayerId == t.OwnerId)
                    {
                        switch (type)
                        {
                            case TileType.ARENA: enemyFactors[e].Arenas++; break;
                            case TileType.BERRYFARM: enemyFactors[e].Farms++; break;
                            case TileType.NORMAL:
                            case TileType.STARTFIELD:
                                enemyFactors[e].Tiles++;
                                break;
                        }
                        break;
                    }
                }
            }
        }
    }

    private readonly void CalculatePomFactors(ref PlayerFactors myFactors, Span<PlayerFactors> enemyFactors)
    {
        short aiPlayerId = Player.PlayerId;
        int maxDistReward = 10; // Max reward for a pom directly on the arena

        int myFire = 0, myWater = 0, myPlant = 0;
        Span<int> enemyFire = stackalloc int[EnemyCount];
        Span<int> enemyWater = stackalloc int[EnemyCount];
        Span<int> enemyPlant = stackalloc int[EnemyCount];

        for (int i = 0; i < PomCount; i++)
        {
            int distReward = 0;
            if (DistToArenaMap.TryGetValue((Poms[i].X, Poms[i].Y), out int dist))
            {
                // dist=0 (on arena) => maxDistReward
                // dist=1 (next to) => maxDistReward - 1
                distReward = Math.Max(0, maxDistReward - dist);
            }

            int terrainReward = 0;
            if (TerrainTypeMap.TryGetValue((Poms[i].X, Poms[i].Y), out var terrain))
                terrainReward = GetTerrainReward(Poms[i].Type, terrain);

            if (Poms[i].OwnerId == aiPlayerId)
            {
                myFactors.Poms++;
                myFactors.PomDistReward += distReward;
                myFactors.PomTerrainReward += terrainReward;
                switch (Poms[i].Type)
                {
                    case PomType.FIRE: myFire++; break;
                    case PomType.WATER: myWater++; break;
                    case PomType.PLANT: myPlant++; break;
                }
            }
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Poms[i].OwnerId == Enemies[e].PlayerId)
                    {
                        enemyFactors[e].Poms++;
                        enemyFactors[e].PomDistReward += distReward;
                        enemyFactors[e].PomTerrainReward += terrainReward;
                        switch (Poms[i].Type)
                        {
                            case PomType.FIRE: enemyFire[e]++; break;
                            case PomType.WATER: enemyWater[e]++; break;
                            case PomType.PLANT: enemyPlant[e]++; break;
                        }
                        break;
                    }
                }
            }
        }

        for (int e = 0; e < EnemyCount; e++)
        {
            // My advantage against this enemy
            myFactors.TypeAdvantage += (myWater * enemyFire[e]) + (myFire * enemyPlant[e]) + (myPlant * enemyWater[e]);

            // Enemy advantage against me
            enemyFactors[e].TypeAdvantage += (enemyWater[e] * myFire) + (enemyFire[e] * myPlant) + (enemyPlant[e] * myWater);

            // Enemy advantage against other enemies
            for (int other = 0; other < EnemyCount; other++)
            {
                if (e != other)
                {
                    enemyFactors[e].TypeAdvantage += (enemyWater[e] * enemyFire[other]) + (enemyFire[e] * enemyPlant[other]) + (enemyPlant[e] * enemyWater[other]);
                }
            }
        }
    }

    private static int GetTerrainReward(PomType pom, TerrainType terrain)
    {
        return pom switch
        {
            PomType.FIRE => terrain switch
            {
                TerrainType.SAVANNA => 2,
                TerrainType.CANYON => 1,
                TerrainType.VOLCANICSOIL => 1,
                _ => 0,
            },
            PomType.WATER => terrain switch
            {
                TerrainType.GLACIER => 2,
                TerrainType.CANYON => 1,
                TerrainType.SWAMP => 1,
                _ => 0,
            },
            PomType.PLANT => terrain switch
            {
                TerrainType.FOREST => 2,
                TerrainType.VOLCANICSOIL => 1,
                TerrainType.SWAMP => 1,
                _ => 0,
            },
            _ => 0,
        };
    }
}
