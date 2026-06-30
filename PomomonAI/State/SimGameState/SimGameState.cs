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

    /// <summary> Maps PlayerId to index in Enemies array. Size 4. </summary>
    public byte[] EnemyIndexMap;

    /// <summary> Maps PomId to index in Poms array. Size 256. </summary>
    public short[] PomIndexMap;

    /// <summary> Bitmask for paid water routes (IDs 0-63). </summary>
    public ulong PaidWaterRoutes0;

    /// <summary> Bitmask for paid water routes (IDs 64-127). </summary>
    public ulong PaidWaterRoutes1;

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

    /// <summary> Global static map for zero-allocation fast lookup of territory index by coordinates. </summary>
    public static Dictionary<(int X, int Y), int> TerritoryIndexMap = new();

    /// <summary> Global static array caching the indices of all Arenas in the Territories array. </summary>
    public static int[] ArenaIndices = Array.Empty<int>();

    /// <summary> Global static tile map configured at session join. Zero-allocation fast lookup for territory types. </summary>
    public static Dictionary<(int X, int Y), TileType> TileTypeMap = new();

    /// <summary> Global static terrain map configured at session join. Zero-allocation fast lookup for terrain types. </summary>
    public static Dictionary<(int X, int Y), TerrainType> TerrainTypeMap = new();

    /// <summary> Global static neighbor map configured at session join. Zero-allocation fast lookup for hex neighbors. </summary>
    public static Dictionary<(int X, int Y), (int X, int Y)[]> NeighborMap = new();

    /// <summary> Total number of arenas on the board. Configured at session join. </summary>
    public static int TotalArenas = 0;

    /// <summary> Global static map for shortest distance from each tile to the nearest arena. </summary>
    public static Dictionary<(int X, int Y), int> DistToArenaMap = new();

    /// <summary> Global static map from each tile to the coordinate of the nearest arena. </summary>
    public static Dictionary<(int X, int Y), (int X, int Y)> ClosestArenaMap = new();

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

        EnemyIndexMap = new byte[16];
        PomIndexMap = new short[4096];
        Array.Fill(EnemyIndexMap, (byte)255);
        Array.Fill(PomIndexMap, (short)-1);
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
        EnemyIndexMap.AsSpan().CopyTo(target.EnemyIndexMap);
        PomIndexMap.AsSpan().CopyTo(target.PomIndexMap);
    }
}
