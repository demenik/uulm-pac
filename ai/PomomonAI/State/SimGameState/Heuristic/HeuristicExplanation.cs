using PomomonAI.Configuration;
using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Generates a detailed Unicode table explaining the current heuristic value.
    /// Safe for logging, but allocates strings/arrays so it should not be used inside MCTS simulations.
    /// </summary>
    public readonly string GetValueExplanationTable(HeuristicWeights w, MatchConfig? config = null)
    {
        PlayerFactors[] enemyFactors = new PlayerFactors[EnemyCount];
        PlayerFactors myFactors = default;

        int incomeTile = config?.Economy?.Income?.Tile ?? 10;
        int incomeFarm = config?.Economy?.Income?.FarmBonus ?? 10;
        double tileScale = Math.Max(0.1, (double)incomeTile / 10.0);
        double farmScale = Math.Max(0.1, (double)incomeFarm / 10.0);

        CalculateAllFactors(ref myFactors, enemyFactors, w, config);

        double bestEnemyScore = 0.0;
        double sumEnemyScore = 0.0;
        int bestEnemyIndex = -1;
        int aliveEnemies = 0;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].IsDisqualified) continue;

            if (
                enemyFactors[i].Poms == 0
                && enemyFactors[i].Arenas == 0
                && enemyFactors[i].Tiles == 0
                && enemyFactors[i].Farms == 0
            )
                continue; // eliminated

            aliveEnemies++;
            sumEnemyScore += enemyFactors[i].Score;
            if (bestEnemyIndex == -1 || enemyFactors[i].Score > bestEnemyScore)
            {
                bestEnemyScore = enemyFactors[i].Score;
                bestEnemyIndex = i;
            }
        }

        double averageOtherEnemies = aliveEnemies > 1 ? (sumEnemyScore - bestEnemyScore) / (aliveEnemies - 1) : 0.0;
        double effectiveEnemyScore = aliveEnemies > 1 ? (bestEnemyScore * 0.7) + (averageOtherEnemies * 0.3) : bestEnemyScore;

        bool allEnemiesEliminated = aliveEnemies == 0 && EnemyCount > 0;
        double finalValue = CalculateFinalValue(myFactors.Score, effectiveEnemyScore, myFactors, w.K, allEnemiesEliminated);
        double scoreDifference = myFactors.Score - effectiveEnemyScore;

        double myPomRatio = PomCount > 0 ? (double)myFactors.Poms / PomCount : 0.0;

        // Calculate sums for avg other
        int sumArenas = 0,
            sumTiles = 0,
            sumFarms = 0,
            sumPoms = 0,
            sumMissingBerries = 0,
            sumDist = 0,
            sumTerrain = 0,
            sumTypeAdv = 0,
            sumSecuredArenas = 0;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].IsDisqualified)
                continue;

            sumArenas += enemyFactors[i].Arenas;
            sumTiles += enemyFactors[i].Tiles;
            sumFarms += enemyFactors[i].Farms;
            sumPoms += enemyFactors[i].Poms;
            sumMissingBerries += enemyFactors[i].MissingBerries;
            sumDist += enemyFactors[i].PomDistReward;
            sumTerrain += enemyFactors[i].PomTerrainReward;
            sumTypeAdv += enemyFactors[i].TypeAdvantage;
            sumSecuredArenas += enemyFactors[i].SecuredArenas;
        }

        static double getEffective(double best, double sum, int count)
        {
            if (count <= 1)
                return best;
            double avgOther = (sum - best) / (count - 1);
            return (best * 0.7) + (avgOther * 0.3);
        }

        static double getAvgOther(double best, double sum, int count)
        {
            if (count <= 1)
                return 0.0;
            return (sum - best) / (count - 1);
        }

        PlayerFactors bestEnemy = bestEnemyIndex >= 0 ? enemyFactors[bestEnemyIndex] : default;
        double bestEnemyPomRatio = PomCount > 0 ? (double)bestEnemy.Poms / PomCount : 0.0;

        double effArenas = getEffective(bestEnemy.Arenas, sumArenas, aliveEnemies);
        double effTiles = getEffective(bestEnemy.Tiles, sumTiles, aliveEnemies);
        double effFarms = getEffective(bestEnemy.Farms, sumFarms, aliveEnemies);
        double effPomRatio = getEffective(bestEnemyPomRatio, PomCount > 0 ? (double)sumPoms / PomCount : 0.0, aliveEnemies);
        double effMissingBerries = getEffective(bestEnemy.MissingBerries, sumMissingBerries, aliveEnemies);
        double effDist = getEffective(bestEnemy.PomDistReward, sumDist, aliveEnemies);
        double effTerrain = getEffective(bestEnemy.PomTerrainReward, sumTerrain, aliveEnemies);
        double effTypeAdv = getEffective(bestEnemy.TypeAdvantage, sumTypeAdv, aliveEnemies);
        double effSecuredArenas = getEffective(bestEnemy.SecuredArenas, sumSecuredArenas, aliveEnemies);

        var headers = new[]
        {
            "Factor",
            "Weight",
            "My AI",
            "Best Enemy",
            "Avg Other",
            "Effective Enemy",
            "Impact (Me - Eff) * W",
        };
        var rows = new string[][]
        {
            new[] { "Arenas", w.Arenas.ToString(), myFactors.Arenas.ToString(), bestEnemy.Arenas.ToString(), getAvgOther(bestEnemy.Arenas, sumArenas, EnemyCount).ToString("F1"), effArenas.ToString("F1"), ((myFactors.Arenas - effArenas) * w.Arenas).ToString("F1") },
            new[] { "Tiles", (w.Tiles * tileScale).ToString("F1"), myFactors.Tiles.ToString(), bestEnemy.Tiles.ToString(), getAvgOther(bestEnemy.Tiles, sumTiles, EnemyCount).ToString("F1"), effTiles.ToString("F1"), ((myFactors.Tiles - effTiles) * (w.Tiles * tileScale)).ToString("F1") },
            new[] { "Farms", (w.Farms * farmScale).ToString("F1"), myFactors.Farms.ToString(), bestEnemy.Farms.ToString(), getAvgOther(bestEnemy.Farms, sumFarms, EnemyCount).ToString("F1"), effFarms.ToString("F1"), ((myFactors.Farms - effFarms) * (w.Farms * farmScale)).ToString("F1") },
            new[] { "Pom Ratio", w.Poms.ToString(), myPomRatio.ToString("F2"), bestEnemyPomRatio.ToString("F2"), getAvgOther(bestEnemyPomRatio, PomCount > 0 ? (double)sumPoms / PomCount : 0.0, EnemyCount).ToString("F2"), effPomRatio.ToString("F2"), ((myPomRatio - effPomRatio) * w.Poms).ToString("F1") },
            new[] { "Missing Berries", w.Starvation.ToString("F1"), myFactors.MissingBerries.ToString(), bestEnemy.MissingBerries.ToString(), getAvgOther(bestEnemy.MissingBerries, sumMissingBerries, EnemyCount).ToString("F1"), effMissingBerries.ToString("F1"), (-(myFactors.MissingBerries - effMissingBerries) * w.Starvation).ToString("F1") },
            new[] { "Dist to Arena", w.Dist.ToString(), myFactors.PomDistReward.ToString(), bestEnemy.PomDistReward.ToString(), getAvgOther(bestEnemy.PomDistReward, sumDist, EnemyCount).ToString("F1"), effDist.ToString("F1"), ((myFactors.PomDistReward - effDist) * w.Dist).ToString("F1") },
            new[] { "Terrain Adv", w.Terrain.ToString(), myFactors.PomTerrainReward.ToString(), bestEnemy.PomTerrainReward.ToString(), getAvgOther(bestEnemy.PomTerrainReward, sumTerrain, EnemyCount).ToString("F1"), effTerrain.ToString("F1"), ((myFactors.PomTerrainReward - effTerrain) * w.Terrain).ToString("F1") },
            new[] { "Type Adv", w.TypeAdv.ToString(), myFactors.TypeAdvantage.ToString(), bestEnemy.TypeAdvantage.ToString(), getAvgOther(bestEnemy.TypeAdvantage, sumTypeAdv, EnemyCount).ToString("F1"), effTypeAdv.ToString("F1"), ((myFactors.TypeAdvantage - effTypeAdv) * w.TypeAdv).ToString("F1") },
            new[] { "Secured Arenas", w.SecuredArena.ToString(), myFactors.SecuredArenas.ToString(), bestEnemy.SecuredArenas.ToString(), getAvgOther(bestEnemy.SecuredArenas, sumSecuredArenas, EnemyCount).ToString("F1"), effSecuredArenas.ToString("F1"), ((myFactors.SecuredArenas - effSecuredArenas) * w.SecuredArena).ToString("F1") },
            new[] { "Kill Bonus", w.KillBonus.ToString(), "0", bestEnemy.KillBonus.ToString("F1"), "-", "-", $"-{bestEnemy.KillBonus:F1}" },
            new[] { "Raw Score", "-", myFactors.Score.ToString("F1"), bestEnemyScore.ToString("F1"), averageOtherEnemies.ToString("F1"), effectiveEnemyScore.ToString("F1"), scoreDifference.ToString("F1") },
            new[] { "Normalized", "-", "-", "-", "-", "-", finalValue.ToString("F4") }
        };

        return Tools.Log.Table("Heuristic Value Details", headers, rows);
    }

}
