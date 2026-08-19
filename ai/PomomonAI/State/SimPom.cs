using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary> Lightweight struct representing a Pomomon on the board. </summary>
public struct SimPom
{
    /// <summary> Unique identifier for this Pom. </summary>
    public short PomId;

    /// <summary> ID of the owning player. </summary>
    public short OwnerId;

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
    /// <param name="mapper">The GuidMapper to map the IDs.</param>
    public static SimPom FromPom(Pom pom, GuidMapper mapper) =>
        new()
        {
            PomId = mapper.GetOrAdd(pom.PomId),
            OwnerId = mapper.GetOrAdd(pom.OwnerId),
            Type = pom.Type,
            X = pom.X,
            Y = pom.Y,
            Fed = pom.Fed,
        };
}
