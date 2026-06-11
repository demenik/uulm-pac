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

    /// <summary> Pre-allocated array of all territories. Sized by caller. </summary>
    public SimTerritory[] Territories;

    /// <summary> Number of valid entries in Enemies. </summary>
    public int EnemyCount;

    /// <summary> Number of valid entries in Poms. </summary>
    public int PomCount;

    /// <summary> Number of valid entries in Territories. </summary>
    public int TerritoryCount;

    /// <summary> Current game phase. </summary>
    public PhaseType CurrentPhase;

    /// <summary> Global static tile map configured at session join. Zero-allocation fast lookup for territory types. </summary>
    public static TileType[,] TileTypeMap = new TileType[0, 0];

    /// <summary> Total number of arenas on the board. Configured at session join. </summary>
    public static int TotalArenas = 0;

    /// <summary>
    /// Creates a new state with externally pre-allocated arrays.
    /// Caller must size the arrays based on MatchConfig and BoardConfig received from the server.
    /// </summary>
    /// <param name="enemies">Pre-allocated array for enemy berry states (max capacity).</param>
    /// <param name="poms">Pre-allocated array for all Poms (max capacity).</param>
    /// <param name="territories">Pre-allocated array for territories (max capacity).</param>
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

    /// <summary> Applies a GAMESTATE message. </summary>
    public void ApplyGameState(GameStateData gameState, Guid playerId)
    {
        EnemyCount = 0;
        PomCount = 0;
        TerritoryCount = 0;

        foreach (var p in gameState.Players)
        {
            if (p.PlayerId == playerId)
            {
                Player = new SimPlayer { PlayerId = p.PlayerId, OwnedBerries = p.Berries };
            }
            else
            {
                if (EnemyCount < Enemies.Length)
                {
                    Enemies[EnemyCount++] = new SimPlayer
                    {
                        PlayerId = p.PlayerId,
                        OwnedBerries = p.Berries,
                    };
                }
            }
        }

        foreach (var p in gameState.Poms)
        {
            if (PomCount < Poms.Length)
                Poms[PomCount++] = SimPom.FromPom(p);
        }

        foreach (var t in gameState.Territory)
        {
            if (TerritoryCount < Territories.Length)
                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t);
        }
    }

    /// <summary> Applies a PHASE_START message. </summary>
    public void ApplyPhaseStart(PhaseStartData phaseStart)
    {
        CurrentPhase = phaseStart.Phase;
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

        int[] enemyArenas = new int[EnemyCount];
        int[] enemyTiles = new int[EnemyCount];
        int[] enemyFarms = new int[EnemyCount];
        int[] enemyPoms = new int[EnemyCount];

        int myArenas = 0,
            myTiles = 0,
            myFarms = 0,
            myPoms = 0,
            myBerries = Player.OwnedBerries;

        for (int i = 0; i < TerritoryCount; i++)
        {
            ref var t = ref Territories[i];
            if (!t.OwnerId.HasValue)
                continue;

            var type = TileTypeMap[t.X, t.Y];
            if (t.OwnerId.Value == aiPlayerId)
            {
                switch (type)
                {
                    case TileType.ARENA:
                        myArenas++;
                        break;
                    case TileType.BERRYFARM:
                        myFarms++;
                        break;
                    case TileType.NORMAL:
                        myTiles++;
                        break;
                }
            }
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Enemies[e].PlayerId == t.OwnerId.Value)
                    {
                        switch (type)
                        {
                            case TileType.ARENA:
                                enemyArenas[e]++;
                                break;
                            case TileType.BERRYFARM:
                                enemyFarms[e]++;
                                break;
                            case TileType.NORMAL:
                                enemyTiles[e]++;
                                break;
                        }
                    }
                }
            }
        }

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == aiPlayerId)
            {
                myPoms++;
            }
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Poms[i].OwnerId == Enemies[e].PlayerId)
                    {
                        enemyPoms[e]++;
                        break;
                    }
                }
            }
        }

        if (TotalArenas > 0 && myArenas == TotalArenas)
            return 1; // Victory

        if (myPoms == 0 && myArenas == 0 && myTiles == 0 && myFarms == 0)
            return -1; // Eliminated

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
            double enemyPomRatio = PomCount > 0 ? (double)enemyPoms[e] / PomCount : 0.0;
            double enemyBerryRatio = (double)Enemies[e].OwnedBerries / (totalBerries + 1.0);

            double enemyScore =
                wArenas * enemyArenas[e]
                + wTiles * enemyTiles[e]
                + wFarms * enemyFarms[e]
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

    /// <summary> Applies a PLACE_UPDATE message. </summary>
    public void ApplyPlaceUpdate(PlaceUpdateData placeUpdate, Guid playerId)
    {
        foreach (var b in placeUpdate.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == b.PlayerId)
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        break;
                    }
                }
            }
        }

        foreach (var p in placeUpdate.Poms)
        {
            if (PomCount < Poms.Length)
                Poms[PomCount++] = SimPom.FromPom(p);
        }
    }

    /// <summary> Applies a MOVE_UPDATE message. </summary>
    public void ApplyMoveUpdate(MoveUpdateData moveUpdate, Guid playerId)
    {
        foreach (var b in moveUpdate.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == b.PlayerId)
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        break;
                    }
                }
            }
        }

        // Apply moved poms
        foreach (var p in moveUpdate.Poms)
        {
            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].PomId == p.PomId)
                {
                    Poms[i] = SimPom.FromPom(p);
                    break;
                }
            }
        }

        // Apply lost poms
        if (moveUpdate.LostPoms != null)
        {
            foreach (var lostPom in moveUpdate.LostPoms)
            {
                RemovePom(lostPom.PomId);
            }
        }
    }

    /// <summary> Applies a FIGHT_UPDATE message. </summary>
    public void ApplyFightUpdate(FightUpdateData fightUpdate)
    {
        foreach (var attack in fightUpdate.Attacks)
        {
            for (int i = PomCount - 1; i >= 0; i--)
            {
                if (Poms[i].X == attack.X && Poms[i].Y == attack.Y)
                {
                    if (Poms[i].OwnerId == attack.Attacker || Poms[i].OwnerId == attack.Target)
                    {
                        if (!attack.Poms.Contains(Poms[i].PomId))
                        {
                            RemovePomAt(i);
                        }
                    }
                }
            }
        }
    }

    /// <summary> Applies an END_MESSAGE. </summary>
    public void ApplyEndMessage(EndMessageData endMessage)
    {
        foreach (var p in endMessage.Poms)
        {
            RemovePom(p.PomId);
        }

        foreach (var t in endMessage.Territory)
        {
            bool found = false;
            for (int i = 0; i < TerritoryCount; i++)
            {
                if (Territories[i].X == t.X && Territories[i].Y == t.Y)
                {
                    Territories[i].OwnerId = t.OwnerId;
                    found = true;
                    break;
                }
            }
            if (!found && TerritoryCount < Territories.Length)
            {
                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t);
            }
        }

        // Eliminate players
        foreach (var elim in endMessage.EliminatedPlayers)
        {
            for (int i = EnemyCount - 1; i >= 0; i--)
            {
                if (Enemies[i].PlayerId == elim)
                {
                    Enemies[i] = Enemies[--EnemyCount];
                    Enemies[EnemyCount] = default;
                }
            }
        }
    }

    private void RemovePom(Guid pomId)
    {
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].PomId == pomId)
            {
                RemovePomAt(i);
                break;
            }
        }
    }

    private void RemovePomAt(int index)
    {
        Poms[index] = Poms[--PomCount];
        Poms[PomCount] = default;
    }
}
