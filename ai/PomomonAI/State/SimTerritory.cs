using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary> Struct representing a territory on the board. </summary>
public struct SimTerritory
{
    /// <summary> ID of the owning player. Is -1 if unclaimed. </summary>
    public short OwnerId;

    /// <summary> X-coordinate on the board. </summary>
    public int X;

    /// <summary> Y-coordinate on the board. </summary>
    public int Y;

    /// <summary> The type of tile this territory sits on. </summary>
    public TileType TileType;

    /// <summary> The type of terrain this territory sits on. </summary>
    public TerrainType TerrainType;

    /// <summary> Converts a PomomonShared Territory class to a SimTerritory struct. </summary>
    /// <param name="territory">The source Territory instance from PomomonShared.</param>
    /// <param name="mapper">The GuidMapper to map the IDs.</param>
    public static SimTerritory FromTerritory(Territory territory, GuidMapper mapper)
    {
        SimGameState.TileTypeMap.TryGetValue((territory.X, territory.Y), out var tileType);
        SimGameState.TerrainTypeMap.TryGetValue((territory.X, territory.Y), out var terrainType);

        return new SimTerritory
        {
            OwnerId = territory.OwnerId.HasValue
                ? mapper.GetOrAdd(territory.OwnerId.Value)
                : (short)-1,
            X = territory.X,
            Y = territory.Y,
            TileType = tileType,
            TerrainType = terrainType
        };
    }
}
