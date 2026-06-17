using PomomonAI.DUCT;
using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary>
/// Zero-allocation game snapshot using only value types and pre-allocated arrays.
/// Serves as the source of truth inside the AI during search.
/// </summary>
public partial struct SimGameState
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

    /// <summary> Global static terrain map configured at session join. Zero-allocation fast lookup for terrain types. </summary>
    public static TerrainType[,] TerrainTypeMap = new TerrainType[0, 0];

    /// <summary> Global static neighbor map configured at session join. Zero-allocation fast lookup for hex neighbors. </summary>
    public static (int X, int Y)[,][] NeighborMap = new (int X, int Y)[0, 0][];

    /// <summary> Global static water route connectivity matrix configured at session join. </summary>
    public static bool[,] WaterRouteMap = new bool[0, 0];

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
        else
            throw new ArgumentException("Target Enemies array is too small.");

        if (target.Poms.Length >= PomCount)
            Array.Copy(Poms, target.Poms, PomCount);
        else
            throw new ArgumentException("Target Poms array is too small.");
        if (target.Territories.Length >= TerritoryCount)
            Array.Copy(Territories, target.Territories, TerritoryCount);
        else
            throw new ArgumentException("Target Territories array is too small.");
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

    /// <summary> Applies a simulated DUCT action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The DUCT action to execute.</param>
    /// <param name="config">The match configuration to query Pom costs.</param>
    /// <param name="random">The random number generator to use.</param>
    public void ApplyAction(Guid playerId, ref DUCT.Action action, MatchConfig config, Random random)
    {
        switch (action.Type)
        {
            case ActionType.Placement:
                ApplyPlacementAction(playerId, ref action, config);
                break;
            case ActionType.Movement:
                ApplyMovementAction(playerId, ref action, config);
                break;
            case ActionType.Fighting:
                ApplyFightingAction(playerId, ref action, config, random);
                break;
        }
    }

    /// <summary> Applies a simulated placement action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The DUCT action to execute.</param>
    /// <param name="config">The match configuration to query Pom costs.</param>
    public void ApplyPlacementAction(Guid playerId, ref DUCT.Action action, MatchConfig config)
    {
        if (action.Type != ActionType.Placement)
            return;

        int costWater = config.Poms.TryGetValue(PomType.WATER, out var wStats) ? wStats.Cost : 2;
        int costPlant = config.Poms.TryGetValue(PomType.PLANT, out var pStats) ? pStats.Cost : 3;
        int costFire = config.Poms.TryGetValue(PomType.FIRE, out var fStats) ? fStats.Cost : 4;

        if (costWater <= 0)
            costWater = 2;
        if (costPlant <= 0)
            costPlant = 3;
        if (costFire <= 0)
            costFire = 4;

        int totalCost =
            (action.PlaceWaterCount * costWater)
            + (action.PlacePlantCount * costPlant)
            + (action.PlaceFireCount * costFire);

        if (Player.PlayerId == playerId)
        {
            if (totalCost > Player.OwnedBerries)
                return;

            Player.OwnedBerries -= totalCost;
            Player.SpentBerries += totalCost;
        }
        else
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                if (Enemies[i].PlayerId == playerId)
                {
                    if (totalCost > Enemies[i].OwnedBerries)
                        return;

                    Enemies[i].OwnedBerries -= totalCost;
                    Enemies[i].SpentBerries += totalCost;
                    break;
                }
            }
        }

        for (int i = 0; i < action.PlaceWaterCount && PomCount < Poms.Length; i++)
        {
            Poms[PomCount++] = new SimPom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = PomType.WATER,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }

        for (int i = 0; i < action.PlacePlantCount && PomCount < Poms.Length; i++)
        {
            Poms[PomCount++] = new SimPom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = PomType.PLANT,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }

        for (int i = 0; i < action.PlaceFireCount && PomCount < Poms.Length; i++)
        {
            Poms[PomCount++] = new SimPom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }
    }

    /// <summary> Applies a simulated movement action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The DUCT action to execute.</param>
    /// <param name="config">The match configuration.</param>
    public void ApplyMovementAction(Guid playerId, ref DUCT.Action action, MatchConfig config)
    {
        if (action.Type != ActionType.Movement)
            return;

        if (action.MoveWaterRoute)
        {
            int toll = config.Economy.Cost.WaterRoutes;
            if (Player.PlayerId == playerId)
            {
                if (toll > Player.OwnedBerries) return;
                Player.OwnedBerries -= toll;
                Player.SpentBerries += toll;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == playerId)
                    {
                        if (toll > Enemies[i].OwnedBerries) return;
                        Enemies[i].OwnedBerries -= toll;
                        Enemies[i].SpentBerries += toll;
                        break;
                    }
                }
            }
        }

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].PomId == action.MovePomId && Poms[i].OwnerId == playerId)
            {
                Poms[i].X = action.MoveToX;
                Poms[i].Y = action.MoveToY;
                break;
            }
        }
    }

    /// <summary> Applies a simulated fighting action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The DUCT action to execute.</param>
    /// <param name="config">The match configuration.</param>
    /// <param name="random">The random number generator to use.</param>
    public void ApplyFightingAction(Guid playerId, ref DUCT.Action action, MatchConfig config, Random random)
    {
        if (action.Type != ActionType.Fighting)
            return;

        SimCombatEvaluator.ResolveCombat(ref this, playerId, ref action, config, random);
    }

    /// <summary>
    /// Initializes the static water route connectivity matrix.
    /// </summary>
    public static void InitializeWaterRoutes(int maxX, int maxY, System.Collections.Generic.List<System.Collections.Generic.List<Coordinate>>? waterRoutes)
    {
        int numTiles = maxX * maxY;
        var newMap = new bool[numTiles, numTiles];
        if (waterRoutes != null)
        {
            foreach (var route in waterRoutes)
            {
                if (route.Count < 2) continue;
                int startX = route[0].X;
                int startY = route[0].Y;
                int endX = route[^1].X;
                int endY = route[^1].Y;

                if (startX >= 0 && startX < maxX && startY >= 0 && startY < maxY &&
                    endX >= 0 && endX < maxX && endY >= 0 && endY < maxY)
                {
                    int startIdx = startY * maxX + startX;
                    int endIdx = endY * maxX + endX;
                    newMap[startIdx, endIdx] = true;
                    newMap[endIdx, startIdx] = true;
                }
            }
        }
        WaterRouteMap = newMap;
    }

    /// <summary>
    /// Clears the static water route map. Use only for testing.
    /// </summary>
    public static void ClearWaterRoutes() => WaterRouteMap = new bool[0, 0];
}
