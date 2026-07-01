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
        public int SecuredArenas;
        public double KillBonus;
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
        int aliveEnemies = 0;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].IsDisqualified)
                continue;

            if (
                enemyFactors[i].Poms == 0
                && enemyFactors[i].Arenas == 0
                && enemyFactors[i].Tiles == 0
                && enemyFactors[i].Farms == 0
            )
                continue; // eliminated

            aliveEnemies++;
            sumEnemyScore += enemyFactors[i].Score;
            if (enemyFactors[i].Score > bestEnemyScore)
                bestEnemyScore = enemyFactors[i].Score;
        }

        double averageOtherEnemies = aliveEnemies > 1 ? (sumEnemyScore - bestEnemyScore) / (aliveEnemies - 1) : 0.0;
        double effectiveEnemyScore = aliveEnemies > 1 ? (bestEnemyScore * 0.7) + (averageOtherEnemies * 0.3) : bestEnemyScore;

        bool allEnemiesEliminated = aliveEnemies == 0 && EnemyCount > 0;
        return CalculateFinalValue(myFactors.Score, effectiveEnemyScore, myFactors, w.K, allEnemiesEliminated);
    }

    /// <summary>
    /// Generates a detailed ASCII/Unicode table explaining the current heuristic value.
    /// Safe for logging, but allocates strings/arrays so it should not be used inside MCTS simulations.
    /// </summary>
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

            bool isArena = false;
            for (int a = 0; a < TotalArenas; a++)
            {
                int aIdx = ArenaIndices[a];
                if (Territories[aIdx].X == Poms[i].X && Territories[aIdx].Y == Poms[i].Y)
                {
                    isArena = true;
                    break;
                }
            }
            if (isArena)
                hunger += ArenaExtraHunger;

            if (Poms[i].OwnerId == Player.PlayerId)
                requiredBerries[0] += hunger;
            else
            {
                int idx = GetEnemyIndex(Poms[i].OwnerId);
                if (idx != -1)
                    requiredBerries[idx + 1] += hunger;
            }
        }

        int incomeTile = config?.Economy?.Income?.Tile ?? 10;
        int incomeFarm = config?.Economy?.Income?.FarmBonus ?? 10;

        double tileScale = Math.Max(0.1, (double)incomeTile / 10.0);
        double farmScale = Math.Max(0.1, (double)incomeFarm / 10.0);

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

        CalculateSecuredArenas(ref myFactors, enemyFactors, w);
        CalculatePomFactors(ref myFactors, enemyFactors);

        double myPomRatio = PomCount > 0 ? (double)myFactors.Poms / PomCount : 0.0;

        int maxRounds = config?.Match?.MaxRounds ?? 30;
        double baseMultiplier = Math.Min(1.0, (double)CurrentRound / (maxRounds * 0.75));
        double baseArenaWeight = w.Arenas * baseMultiplier;

        double myArenaMultiplier =
            1.0 + ((double)myFactors.Arenas / Math.Max(1, TotalArenas)) * baseMultiplier;

        myFactors.Score =
            (baseArenaWeight * myArenaMultiplier) * myFactors.Arenas
            + (w.Tiles * tileScale) * myFactors.Tiles
            + (w.Farms * farmScale) * myFactors.Farms
            + w.Poms * myPomRatio
            - w.Starvation * myFactors.MissingBerries
            + w.Dist * myFactors.PomDistReward
            + w.Terrain * myFactors.PomTerrainReward
            + w.TypeAdv * myFactors.TypeAdvantage
            + SecuredArenaScore(myFactors.SecuredArenas, w) * baseMultiplier;

        double bestEnemyBaseScore = 0.0;
        Span<double> enemyArenaMultipliers = stackalloc double[EnemyCount];

        for (int i = 0; i < EnemyCount; i++)
        {
            double enemyPomRatio = PomCount > 0 ? (double)enemyFactors[i].Poms / PomCount : 0.0;

            double killProgress = Math.Max(0.0, 1.0 - (double)enemyFactors[i].Poms / w.MaxRelevantPoms);
            enemyFactors[i].KillBonus = killProgress * killProgress * w.KillBonus;

            double enemyArenaMultiplier =
                1.0 + ((double)enemyFactors[i].Arenas / Math.Max(1, TotalArenas)) * baseMultiplier;
            enemyArenaMultipliers[i] = enemyArenaMultiplier;

            enemyFactors[i].Score =
                (baseArenaWeight * enemyArenaMultiplier) * enemyFactors[i].Arenas
                + (w.Tiles * tileScale) * enemyFactors[i].Tiles
                + (w.Farms * farmScale) * enemyFactors[i].Farms
                + w.Poms * enemyPomRatio
                - w.Starvation * enemyFactors[i].MissingBerries
                + w.Dist * enemyFactors[i].PomDistReward
                + w.Terrain * enemyFactors[i].PomTerrainReward
                + w.TypeAdv * enemyFactors[i].TypeAdvantage
                + SecuredArenaScore(enemyFactors[i].SecuredArenas, w) * baseMultiplier
                - enemyFactors[i].KillBonus;

            if (enemyFactors[i].Score > bestEnemyBaseScore)
                bestEnemyBaseScore = enemyFactors[i].Score;
        }

        double safeEnemyScore = Math.Max(0.1, bestEnemyBaseScore);
        double scoreRatio = myFactors.Score / safeEnemyScore;
        double leadMultiplier = Math.Max(0.0, Math.Min(1.0, (scoreRatio - 1.5) * 2.0));
        double endgameMultiplier = Math.Min(1.0, baseMultiplier + leadMultiplier * 0.5);

        double arenaMultiplierDelta = endgameMultiplier - baseMultiplier;
        double extraArenaWeight = w.Arenas * arenaMultiplierDelta;

        myFactors.Score +=
            (myFactors.Arenas * extraArenaWeight) * myArenaMultiplier
            + SecuredArenaScore(myFactors.SecuredArenas, w) * arenaMultiplierDelta;

        for (int i = 0; i < EnemyCount; i++)
        {
            double enemyArenaMultiplier = enemyArenaMultipliers[i];

            enemyFactors[i].Score +=
                (enemyFactors[i].Arenas * extraArenaWeight) * enemyArenaMultiplier
                + SecuredArenaScore(enemyFactors[i].SecuredArenas, w) * arenaMultiplierDelta;
        }
    }

    /// <summary>
    /// Computes the raw (un-time-scaled) reward for a player's secured arenas, coupled to the
    /// sweep progress. The per-arena reward grows quadratically with the fraction of total arenas
    /// secured, so securing the first arena early is cheap, while securing the last arenas needed
    /// for the all-arena win condition is highly rewarded. This prevents the AI from abandoning its
    /// berry economy to rush a single arena in the opening.
    /// </summary>
    private static double SecuredArenaScore(int securedArenas, HeuristicWeights w)
    {
        if (securedArenas <= 0 || SimGameState.TotalArenas <= 0)
            return 0.0;

        double sweepProgress = (double)securedArenas / SimGameState.TotalArenas;
        return w.SecuredArena * securedArenas * sweepProgress * sweepProgress;
    }

    private readonly double CalculateFinalValue(
        double myScore,
        double bestEnemyScore,
        PlayerFactors myFactors,
        double k,
        bool allEnemiesEliminated
    )
    {
        if (Player.IsDisqualified)
            return -1.0; // Disqualified/Lost

        if (
            myFactors.Poms == 0
            && myFactors.Arenas == 0
            && myFactors.Tiles == 0
            && myFactors.Farms == 0
        )
            return -1.0; // eliminated

        if (allEnemiesEliminated)
            return 1.0; // Win-Con 1: Only party with Poms + Territories

        if (TotalArenas > 0 && myFactors.Arenas == TotalArenas)
            return 1.0; // Win-Con 2: All arenas secured

        double scoreDifference = myScore - bestEnemyScore;
        return scoreDifference / (k + Math.Abs(scoreDifference));
    }
}
