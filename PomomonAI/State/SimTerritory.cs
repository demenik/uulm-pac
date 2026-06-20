using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary> Struct representing a territory on the board. </summary>
public struct SimTerritory
{
    /// <summary> ID of the owning player. Is null if unclaimed. </summary>
    public Guid? OwnerId;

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
    public static SimTerritory FromTerritory(Territory territory)
    {
        SimGameState.TileTypeMap.TryGetValue((territory.X, territory.Y), out var tileType);
        SimGameState.TerrainTypeMap.TryGetValue((territory.X, territory.Y), out var terrainType);

        return new SimTerritory
        {
            OwnerId = territory.OwnerId,
            X = territory.X,
            Y = territory.Y,
            TileType = tileType,
            TerrainType = terrainType
        };
    }
}
