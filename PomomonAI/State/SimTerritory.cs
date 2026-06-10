using System;
using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary>
/// Lightweight struct representing a territory on the board.
/// </summary>
public struct SimTerritory
{
    /// <summary> X-coordinate of the territory. </summary>
    public int X;

    /// <summary> Y-coordinate of the territory. </summary>
    public int Y;

    /// <summary> The player ID controlling this territory. Null if neutral. </summary>
    public Guid? OwnerId;

    /// <summary> The type of the tile (e.g., NORMAL, ARENA, BERRYFARM). </summary>
    public TileType Type;

    /// <summary> The terrain type of the tile (e.g., FOREST, VULCANO, GLACIER). </summary>
    public TerrainType Terrain;
}
