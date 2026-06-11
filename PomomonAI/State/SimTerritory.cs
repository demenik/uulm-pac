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

    /// <summary> Converts a PomomonShared Territory class to a SimTerritory struct. </summary>
    /// <param name="territory">The source Territory instance from PomomonShared.</param>
    public static SimTerritory FromTerritory(Territory territory) =>
        new()
        {
            OwnerId = territory.OwnerId,
            X = territory.X,
            Y = territory.Y,
        };
}
