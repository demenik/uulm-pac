using PomomonAI.Configuration;
using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Holds the individual evaluation factors for a specific player.
    /// </summary>
    private struct PlayerFactors
    {
        public int Arenas;
        public int Tiles;
        public int Farms;
        public int Poms;
        public int MissingBerries;
        public int PomDistReward;
        public int PomTerrainReward;
        public int TypeAdvantage;
        public double Score;
    }

    /// <summary>
    /// Computes a heuristic value for this state from the AI player's perspective.
    /// Uses zero-allocation logic with span and stackalloc to avoid heap pressure during MCTS.
    /// </summary>
    public readonly double ComputeValue(HeuristicWeights w, MatchConfig? config = null)
    {
        Span<PlayerFactors> enemyFactors = stackalloc PlayerFactors[EnemyCount];
        PlayerFactors myFactors = default;

        CalculateAllFactors(ref myFactors, enemyFactors, w, config);

        double bestEnemyScore = 0.0;
        double sumEnemyScore = 0.0;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].IsDisqualified)
                continue;

            sumEnemyScore += enemyFactors[i].Score;
            if (enemyFactors[i].Score > bestEnemyScore)
                bestEnemyScore = enemyFactors[i].Score;
        }

        double averageOtherEnemies = EnemyCount > 1 ? (sumEnemyScore - bestEnemyScore) / (EnemyCount - 1) : 0.0;
        double effectiveEnemyScore = (bestEnemyScore * 0.7) + (averageOtherEnemies * 0.3);

        return CalculateFinalValue(myFactors.Score, effectiveEnemyScore, myFactors, w.K);
    }

    /// <summary>
    /// Generates a detailed ASCII/Unicode table explaining the current heuristic value.
    /// Safe for logging, but allocates strings/arrays so it should not be used inside MCTS simulations.
    /// </summary>
    public readonly string GetValueExplanationTable(HeuristicWeights w, MatchConfig? config = null)
    {
        PlayerFactors[] enemyFactors = new PlayerFactors[EnemyCount];
        PlayerFactors myFactors = default;

        CalculateAllFactors(ref myFactors, enemyFactors, w, config);

        double bestEnemyScore = 0.0;
        double sumEnemyScore = 0.0;
        int bestEnemyIndex = -1;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].IsDisqualified) continue;

            sumEnemyScore += enemyFactors[i].Score;
            if (bestEnemyIndex == -1 || enemyFactors[i].Score > bestEnemyScore)
            {
                bestEnemyScore = enemyFactors[i].Score;
                bestEnemyIndex = i;
            }
        }

        double averageOtherEnemies = EnemyCount > 1 ? (sumEnemyScore - bestEnemyScore) / (EnemyCount - 1) : 0.0;
        double effectiveEnemyScore = (bestEnemyScore * 0.7) + (averageOtherEnemies * 0.3);

        double finalValue = CalculateFinalValue(myFactors.Score, effectiveEnemyScore, myFactors, w.K);
        double scoreDifference = myFactors.Score - effectiveEnemyScore;

        double myPomRatio = PomCount > 0 ? (double)myFactors.Poms / PomCount : 0.0;

        string bestEnemyPomRatioStr = bestEnemyIndex >= 0 ? (PomCount > 0 ? ((double)enemyFactors[bestEnemyIndex].Poms / PomCount).ToString("F2") : "0.00") : "0.00";
        string bestEnemyMissingBerriesStr = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].MissingBerries.ToString() : "0";
        string bestEnemyArenas = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].Arenas.ToString() : "0";
        string bestEnemyTiles = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].Tiles.ToString() : "0";
        string bestEnemyFarms = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].Farms.ToString() : "0";
        string bestEnemyDistReward = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].PomDistReward.ToString() : "0";
        string bestEnemyTerrainReward = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].PomTerrainReward.ToString() : "0";
        string bestEnemyTypeAdv = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].TypeAdvantage.ToString() : "0";

        var headers = new[] { "Factor", "Weight", "My AI", "Best Enemy", "Impact (Me - Enemy) * Weight" };
        var rows = new string[][]
        {
            new[] { "Arenas", w.Arenas.ToString(), myFactors.Arenas.ToString(), bestEnemyArenas, ((myFactors.Arenas - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].Arenas : 0)) * w.Arenas).ToString("F1") },
            new[] { "Tiles", w.Tiles.ToString(), myFactors.Tiles.ToString(), bestEnemyTiles, ((myFactors.Tiles - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].Tiles : 0)) * w.Tiles).ToString("F1") },
            new[] { "Farms", w.Farms.ToString(), myFactors.Farms.ToString(), bestEnemyFarms, ((myFactors.Farms - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].Farms : 0)) * w.Farms).ToString("F1") },
            new[] { "Pom Ratio", w.Poms.ToString(), myPomRatio.ToString("F2"), bestEnemyPomRatioStr, ((myPomRatio - (bestEnemyIndex >= 0 ? (PomCount > 0 ? (double)enemyFactors[bestEnemyIndex].Poms / PomCount : 0.0) : 0.0)) * w.Poms).ToString("F1") },
            new[] { "Missing Berries", w.Starvation.ToString(), myFactors.MissingBerries.ToString(), bestEnemyMissingBerriesStr, (-(myFactors.MissingBerries - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].MissingBerries : 0)) * w.Starvation).ToString("F1") },
            new[] { "Dist to Arena", w.Dist.ToString(), myFactors.PomDistReward.ToString(), bestEnemyDistReward, ((myFactors.PomDistReward - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].PomDistReward : 0)) * w.Dist).ToString("F1") },
            new[] { "Terrain Adv", w.Terrain.ToString(), myFactors.PomTerrainReward.ToString(), bestEnemyTerrainReward, ((myFactors.PomTerrainReward - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].PomTerrainReward : 0)) * w.Terrain).ToString("F1") },
            new[] { "Type Adv", w.TypeAdv.ToString(), myFactors.TypeAdvantage.ToString(), bestEnemyTypeAdv, ((myFactors.TypeAdvantage - (bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex].TypeAdvantage : 0)) * w.TypeAdv).ToString("F1") },
            new[] { "Raw Score", "-", myFactors.Score.ToString("F1"), effectiveEnemyScore.ToString("F1"), scoreDifference.ToString("F1") },
            new[] { "Normalized", "-", "-", "-", finalValue.ToString("F4") }
        };

        return Tools.Log.Table("Heuristic Value Details", headers, rows);
    }

    private readonly void CalculateAllFactors(
        ref PlayerFactors myFactors,
        Span<PlayerFactors> enemyFactors,
        HeuristicWeights w,
        MatchConfig? config
    )
    {
        CalculateTerritoryFactors(ref myFactors, enemyFactors);

        Span<int> requiredBerries = stackalloc int[EnemyCount + 1];
        requiredBerries.Clear();

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].Fed)
                continue;

            int hunger = Poms[i].Type switch
            {
                PomType.WATER => HungerWater,
                PomType.PLANT => HungerPlant,
                PomType.FIRE => HungerFire,
                _ => HungerWater,
            };
            if (
                TileTypeMap.TryGetValue((Poms[i].X, Poms[i].Y), out var pomTileType)
                && pomTileType == TileType.ARENA
            )
                hunger += ArenaExtraHunger;

            if (Poms[i].OwnerId == Player.PlayerId)
                requiredBerries[0] += hunger;
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Enemies[e].PlayerId == Poms[i].OwnerId)
                    {
                        requiredBerries[e + 1] += hunger;
                        break;
                    }
                }
            }
        }

        int incomeTile = config?.Economy?.Income?.Tile ?? 1;
        int incomeFarm = config?.Economy?.Income?.FarmBonus ?? 1;

        int myIncome =
            (myFactors.Arenas + myFactors.Farms + myFactors.Tiles) * incomeTile
            + myFactors.Farms * incomeFarm;

        myFactors.MissingBerries = Math.Max(
            0,
            requiredBerries[0] - (Player.OwnedBerries + myIncome)
        );

        for (int i = 0; i < EnemyCount; i++)
        {
            int enemyIncome =
                (enemyFactors[i].Arenas + enemyFactors[i].Farms + enemyFactors[i].Tiles)
                    * incomeTile
                + enemyFactors[i].Farms * incomeFarm;

            enemyFactors[i].MissingBerries = Math.Max(
                0,
                requiredBerries[i + 1] - (Enemies[i].OwnedBerries + enemyIncome)
            );
        }

        CalculatePomFactors(ref myFactors, enemyFactors);

        double myPomRatio = PomCount > 0 ? (double)myFactors.Poms / PomCount : 0.0;

        myFactors.Score =
            w.Arenas * myFactors.Arenas
            + w.Tiles * myFactors.Tiles
            + w.Farms * myFactors.Farms
            + w.Poms * myPomRatio
            - w.Starvation * myFactors.MissingBerries
            + w.Dist * myFactors.PomDistReward
            + w.Terrain * myFactors.PomTerrainReward
            + w.TypeAdv * myFactors.TypeAdvantage;

        for (int i = 0; i < EnemyCount; i++)
        {
            double enemyPomRatio = PomCount > 0 ? (double)enemyFactors[i].Poms / PomCount : 0.0;

            enemyFactors[i].Score =
                w.Arenas * enemyFactors[i].Arenas
                + w.Tiles * enemyFactors[i].Tiles
                + w.Farms * enemyFactors[i].Farms
                + w.Poms * enemyPomRatio
                - w.Starvation * enemyFactors[i].MissingBerries
                + w.Dist * enemyFactors[i].PomDistReward
                + w.Terrain * enemyFactors[i].PomTerrainReward
                + w.TypeAdv * enemyFactors[i].TypeAdvantage;
        }
    }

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

    private readonly double CalculateFinalValue(
        double myScore,
        double bestEnemyScore,
        PlayerFactors myFactors,
        double k
    )
    {
        if (Player.IsDisqualified)
            return -1.0; // Disqualified/Lost

        if (TotalArenas > 0 && myFactors.Arenas == TotalArenas)
            return 1.0; // Victory

        if (myFactors.Poms == 0 && myFactors.Arenas == 0 && myFactors.Tiles == 0 && myFactors.Farms == 0)
            return -1.0; // Eliminated

        double scoreDifference = myScore - bestEnemyScore;
        return scoreDifference / (k + Math.Abs(scoreDifference));
    }
}
