using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary>
/// Zero-allocation game snapshot using only value types and pre-allocated arrays.
/// Serves as the source of truth inside the AI during search.
/// </summary>
public struct SimGameState
{
    /// <summary> AI player's berry state. </summary>
    public SimPlayer Player;

    /// <summary> Pre-allocated array of enemy berry states. Sized by caller after receiving config. </summary>
    public SimPlayer[] Enemies;

    /// <summary> Pre-allocated array of all Poms on the board. Sized by caller after receiving config. </summary>
    public SimPom[] Poms;

    /// <summary> Pre-allocated array of all territories. Sized by caller after receiving config. </summary>
    public SimTerritory[] Territories;

    /// <summary> Number of valid entries in Enemies. </summary>
    public int EnemyCount;

    /// <summary> Number of valid entries in Poms. </summary>
    public int PomCount;

    /// <summary> Number of valid entries in Territories. </summary>
    public int TerritoryCount;

    /// <summary> Current game phase. </summary>
    public PhaseType CurrentPhase;

    /// <summary>
    /// Creates a new state with externally pre-allocated arrays.
    /// Caller must size the arrays based on MatchConfig and BoardConfig received from the server.
    /// </summary>
    /// <param name="enemies">Pre-allocated array for enemy berry states (max capacity).</param>
    /// <param name="poms">Pre-allocated array for all Poms (max capacity).</param>
    /// <param name="territories">Pre-allocated array for all territories (max capacity).</param>
    public SimGameState(SimPlayer[] enemies, SimPom[] poms, SimTerritory[] territories)
    {
        Enemies = enemies;
        Poms = poms;
        Territories = territories;
        EnemyCount = 0;
        PomCount = 0;
        TerritoryCount = 0;
        CurrentPhase = PhaseType.SUPPLY_PHASE;
        Player = default;
    }

    /// <summary> Fast-clones this state into a pre-allocated target (no heap alloc). </summary>
    /// <param name="target">Pre-allocated SimGameState to receive the copy (must have arrays at least as large).</param>
    public readonly void DeepCloneTo(ref SimGameState target)
    {
        target.Player = Player;
        target.EnemyCount = EnemyCount;
        target.PomCount = PomCount;
        target.TerritoryCount = TerritoryCount;
        target.CurrentPhase = CurrentPhase;
        if (target.Enemies.Length >= EnemyCount)
            Array.Copy(Enemies, target.Enemies, EnemyCount);
        if (target.Poms.Length >= PomCount)
            Array.Copy(Poms, target.Poms, PomCount);
        if (target.Territories.Length >= TerritoryCount)
            Array.Copy(Territories, target.Territories, TerritoryCount);
    }

    /// <summary>
    /// Computes a heuristic value for this state from the AI player's perspective.
    /// Formula: (myScore - bestEnemyScore) where score = w1*arenas + w2*tiles + w3*farms + w4*poms + w5*berries.
    /// Returns double.MaxValue if the AI has won, double.MinValue if eliminated.
    /// Higher values are better for the AI.
    /// </summary>
    public readonly double ComputeValue()
    {
        const int wArenas = 100;
        const int wTiles = 10;
        const int wFarms = 50;
        const int wPoms = 30;
        const int wBerries = 1;
        const double k = 500;

        Guid aiPlayerId = Player.PlayerId;

        int totalBerries = Player.OwnedBerries;
        for (int e = 0; e < EnemyCount; e++)
            totalBerries += Enemies[e].OwnedBerries;

        // TODO: Track arena/tile/farm ownership in SimGameState
        int myArenas = 0,
            myTiles = 0,
            myFarms = 0,
            myPoms = 0,
            myBerries = Player.OwnedBerries;

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == aiPlayerId)
                myPoms++;
        }

        // TODO: Check if AI controls all arenas (AI won) -> return 1

        if (myPoms == 0 && myArenas == 0 && myTiles == 0 && myFarms == 0)
            return -1;

        double myPomRatio = PomCount > 0 ? (double)myPoms / PomCount : 0.0;
        double myBerryRatio = (double)myBerries / (totalBerries + 1.0);

        double myScore =
            wArenas * myArenas
            + wTiles * myTiles
            + wFarms * myFarms
            + wPoms * myPomRatio
            + wBerries * myBerryRatio;

        double bestEnemyScore = 0.0;

        for (int e = 0; e < EnemyCount; e++)
        {
            // TODO: Track enemy arena/tile/farm counts
            int enemyArenas = 0,
                enemyTiles = 0,
                enemyFarms = 0,
                enemyPoms = 0,
                enemyBerries = Enemies[e].OwnedBerries;

            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].OwnerId == Enemies[e].PlayerId)
                    enemyPoms++;
            }

            double enemyPomRatio = PomCount > 0 ? (double)enemyPoms / PomCount : 0.0;
            double enemyBerryRatio = (double)enemyBerries / (totalBerries + 1.0);

            double enemyScore =
                wArenas * enemyArenas
                + wTiles * enemyTiles
                + wFarms * enemyFarms
                + wPoms * enemyPomRatio
                + wBerries * enemyBerryRatio;

            if (enemyScore > bestEnemyScore)
                bestEnemyScore = enemyScore;
        }

        double scoreDifference = myScore - bestEnemyScore;
        return scoreDifference / (k + Math.Abs(scoreDifference));
    }

    /// <summary> Applies a SUPPLY_UPDATE message to update this state. </summary>
    /// <param name="supply">The supply update data from the server.</param>
    /// <param name="playerId">The AI's own player ID to identify its berry info.</param>
    public void ApplySupplyUpdate(SupplyUpdateData supply, Guid playerId)
    {
        EnemyCount = 0;
        PomCount = 0;

        foreach (var b in supply.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player = new SimPlayer
                {
                    PlayerId = b.PlayerId,
                    OwnedBerries = b.Total,
                    SpentBerries = b.Spent,
                    GainedBerries = b.Gained,
                };
            }
            else
            {
                if (EnemyCount >= Enemies.Length)
                    continue;

                Enemies[EnemyCount++] = new SimPlayer
                {
                    PlayerId = b.PlayerId,
                    OwnedBerries = b.Total,
                    SpentBerries = b.Spent,
                    GainedBerries = b.Gained,
                };
            }
        }

        foreach (var p in supply.Poms)
        {
            if (PomCount >= Poms.Length)
                break;

            Poms[PomCount++] = SimPom.FromPom(p);
        }
    }
}
