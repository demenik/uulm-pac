using PomomonAI.MCTS;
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

    /// <summary> Current game round. </summary>
    public int CurrentRound;

    /// <summary> Current game phase. </summary>
    public PhaseType CurrentPhase;

    /// <summary> Cached cost for a Water Pomomon, updated at the start of the search. </summary>
    public static int CostWater = 2;
    /// <summary> Cached cost for a Plant Pomomon, updated at the start of the search. </summary>
    public static int CostPlant = 3;
    /// <summary> Cached cost for a Fire Pomomon, updated at the start of the search. </summary>
    public static int CostFire = 4;
    /// <summary> Cached toll cost for using a water route, updated at the start of the search. </summary>
    public static int WaterRouteToll = 0;
    /// <summary> Cached hunger for a Water Pomomon, updated at the start of the search. </summary>
    public static int HungerWater = 2;
    /// <summary> Cached hunger for a Plant Pomomon, updated at the start of the search. </summary>
    public static int HungerPlant = 2;
    /// <summary> Cached hunger for a Fire Pomomon, updated at the start of the search. </summary>
    public static int HungerFire = 2;
    /// <summary> Cached arena extra hunger cost, updated at the start of the search. </summary>
    public static int ArenaExtraHunger = 2;

    /// <summary> Bitmask for paid water routes (IDs 0-63). </summary>
    public ulong PaidWaterRoutes0;

    /// <summary> Bitmask for paid water routes (IDs 64-127). </summary>
    public ulong PaidWaterRoutes1;

    /// <summary> Global static map for zero-allocation fast lookup of territory index by coordinates. </summary>
    public static Dictionary<(int X, int Y), int> TerritoryIndexMap = new();

    /// <summary> Global static tile map configured at session join. Zero-allocation fast lookup for territory types. </summary>
    public static Dictionary<(int X, int Y), TileType> TileTypeMap = new();

    /// <summary> Global static terrain map configured at session join. Zero-allocation fast lookup for terrain types. </summary>
    public static Dictionary<(int X, int Y), TerrainType> TerrainTypeMap = new();

    /// <summary> Global static neighbor map configured at session join. Zero-allocation fast lookup for hex neighbors. </summary>
    public static Dictionary<(int X, int Y), (int X, int Y)[]> NeighborMap = new();

    /// <summary> Global static water route connectivity matrix configured at session join. </summary>
    public static HashSet<((int X, int Y), (int X, int Y))> WaterRouteMap = new();

    /// <summary> Global static water route ID map configured at session join. </summary>
    public static Dictionary<((int X, int Y), (int X, int Y)), int> WaterRouteIdMap = new();

    /// <summary> Total number of arenas on the board. Configured at session join. </summary>
    public static int TotalArenas = 0;

    /// <summary> Global static map for shortest distance from each tile to the nearest arena. </summary>
    public static Dictionary<(int X, int Y), int> DistToArenaMap = new();

    /// <summary> Checks if the water route is already paid this phase. </summary>
    public readonly bool IsWaterRoutePaid(int routeId)
    {
        if (routeId < 64)
            return (PaidWaterRoutes0 & (1UL << routeId)) != 0;
        else if (routeId < 128)
            return (PaidWaterRoutes1 & (1UL << (routeId - 64))) != 0;
        return true;
    }

    /// <summary> Marks a water route as paid. </summary>
    public void MarkWaterRoutePaid(int routeId)
    {
        if (routeId < 64)
            PaidWaterRoutes0 |= (1UL << routeId);
        else if (routeId < 128)
            PaidWaterRoutes1 |= (1UL << (routeId - 64));
    }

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
        Player = new SimPlayer { PlayerId = -1 };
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
        target.CurrentRound = CurrentRound;
        target.PaidWaterRoutes0 = PaidWaterRoutes0;
        target.PaidWaterRoutes1 = PaidWaterRoutes1;

        Enemies.AsSpan(0, EnemyCount).CopyTo(target.Enemies);
        Poms.AsSpan(0, PomCount).CopyTo(target.Poms);
        Territories.AsSpan(0, TerritoryCount).CopyTo(target.Territories);
    }

    /// <summary> Applies a simulated MCTS action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration to query Pom costs.</param>
    /// <param name="random">The random number generator to use.</param>
    public void ApplyAction(short playerId, ref MCTS.Action action, MatchConfig config, Random random)
    {
        if (action.Type == ActionType.None)
        {
            if (Player.PlayerId == playerId)
                Player.PassedThisPhase = true;
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == playerId)
                    {
                        Enemies[i].PassedThisPhase = true;
                        break;
                    }
                }
            }
            return;
        }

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
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration to query Pom costs.</param>
    public void ApplyPlacementAction(short playerId, ref MCTS.Action action, MatchConfig config)
    {
        if (action.Type != ActionType.Placement)
            return;

        int totalCost =
            (action.PlaceWaterCount * CostWater)
            + (action.PlacePlantCount * CostPlant)
            + (action.PlaceFireCount * CostFire);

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
                PomId = (short)(1000 + PomCount),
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
                PomId = (short)(1000 + PomCount),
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
                PomId = (short)(1000 + PomCount),
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }

        UpdateTerritoryOwnership(action.PlaceX, action.PlaceY, config);
    }

    /// <summary> Applies a simulated movement action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration.</param>
    public void ApplyMovementAction(short playerId, ref MCTS.Action action, MatchConfig config)
    {
        if (action.Type != ActionType.Movement)
            return;

        if (action.MoveWaterRoute)
        {
            int routeId = -1;
            if (
                WaterRouteIdMap.TryGetValue(
                    ((action.MoveFromX, action.MoveFromY), (action.MoveToX, action.MoveToY)),
                    out int id
                )
            )
                routeId = id;

            if (routeId != -1 && !IsWaterRoutePaid(routeId))
            {
                int toll = WaterRouteToll;
                if (Player.PlayerId == playerId)
                {
                    if (toll > Player.OwnedBerries) return;
                    Player.OwnedBerries -= toll;
                    Player.SpentBerries += toll;
                }
                else
                {
                    bool found = false;
                    for (int i = 0; i < EnemyCount; i++)
                    {
                        if (Enemies[i].PlayerId == playerId)
                        {
                            if (toll > Enemies[i].OwnedBerries) return;
                            Enemies[i].OwnedBerries -= toll;
                            Enemies[i].SpentBerries += toll;
                            found = true;
                            break;
                        }
                    }
                    if (!found) return;
                }
                MarkWaterRoutePaid(routeId);
            }
        }

        int movedCount = 0;
        for (int i = 0; i < PomCount && movedCount < action.MoveCount; i++)
        {
            if (
                Poms[i].OwnerId == playerId
                && Poms[i].X == action.MoveFromX
                && Poms[i].Y == action.MoveFromY
                && Poms[i].Type == action.MovePomType
                && !Poms[i].ActedThisPhase
            )
            {
                Poms[i].X = action.MoveToX;
                Poms[i].Y = action.MoveToY;
                Poms[i].ActedThisPhase = true;
                movedCount++;
            }
        }

        if (movedCount > 0)
        {
            UpdateTerritoryOwnership(action.MoveFromX, action.MoveFromY, config);
            UpdateTerritoryOwnership(action.MoveToX, action.MoveToY, config);
        }
    }

    /// <summary> Applies a simulated fighting action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration.</param>
    /// <param name="random">The random number generator to use.</param>
    public void ApplyFightingAction(
        short playerId,
        ref MCTS.Action action,
        MatchConfig config,
        Random random
    )
    {
        if (action.Type != ActionType.Fighting)
            return;

        SimCombatEvaluator.ResolveCombat(ref this, playerId, ref action, config, random);
        UpdateTerritoryOwnership(action.FightX, action.FightY, config);
    }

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

    /// <summary>
    /// Initializes the static water route connectivity matrix.
    /// </summary>
    public static void InitializeWaterRoutes(List<List<Coordinate>>? waterRoutes)
    {
        WaterRouteMap.Clear();
        WaterRouteIdMap.Clear();
        if (waterRoutes != null)
        {
            int currentId = 0;
            foreach (var route in waterRoutes)
            {
                if (route.Count < 2) continue;
                int startX = route[0].X;
                int startY = route[0].Y;
                int endX = route[^1].X;
                int endY = route[^1].Y;

                WaterRouteMap.Add(((startX, startY), (endX, endY)));
                WaterRouteMap.Add(((endX, endY), (startX, startY)));

                WaterRouteIdMap[((startX, startY), (endX, endY))] = currentId++;
                WaterRouteIdMap[((endX, endY), (startX, startY))] = currentId++;
            }
        }
    }

    /// <summary>
    /// Clears the static water route map. Use only for testing.
    /// </summary>
    public static void ClearWaterRoutes()
    {
        WaterRouteMap.Clear();
        WaterRouteIdMap.Clear();
    }
}
