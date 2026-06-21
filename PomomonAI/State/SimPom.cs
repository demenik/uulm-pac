using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary> Lightweight struct representing a Pomomon on the board. </summary>
public struct SimPom
{
    /// <summary> Unique identifier for this Pom. </summary>
    public Guid PomId;

    /// <summary> ID of the owning player. </summary>
    public Guid OwnerId;

    /// <summary> Element type (FIRE, WATER, PLANT). </summary>
    public PomType Type;

    /// <summary> X-coordinate on the board. </summary>
    public int X;

    /// <summary> Y-coordinate on the board. </summary>
    public int Y;

    /// <summary> Whether the Pom was fed this round. New Poms start fed=true. </summary>
    public bool Fed;

    /// <summary> Whether the Pom has already acted in the current phase. </summary>
    public bool ActedThisPhase;

    /// <summary> Converts a PomomonShared Pom class to a SimPom struct. </summary>
    /// <param name="pom">The source Pom instance from PomomonShared.</param>
    public static SimPom FromPom(Pom pom) =>
        new()
        {
            PomId = pom.PomId,
            OwnerId = pom.OwnerId,
            Type = pom.Type,
            X = pom.X,
            Y = pom.Y,
            Fed = pom.Fed,
        };
}
