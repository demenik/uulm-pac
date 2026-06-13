using System.Runtime.InteropServices;

namespace PomomonAI.DUCT;

/// <summary>
/// Defines the types of actions inside DUCT simulation.
/// </summary>
public enum ActionType : byte
{
    /// <summary> No action. </summary>
    None,
    /// <summary> Placing new Poms. </summary>
    Placement,
    /// <summary> Moving a Pom. </summary>
    Movement,
    /// <summary> Fighting an enemy at a location. </summary>
    Fighting
}

/// <summary>
/// A memory-efficient, zero-allocation action union.
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public struct Action
{
    /// <summary> The type of the action. </summary>
    [FieldOffset(0)]
    public ActionType Type;

    /// <summary> A placeholder ID for the action. </summary>
    [FieldOffset(1)]
    public byte ActionId;

    // Placement
    /// <summary> X coordinate for placement. </summary>
    [FieldOffset(4)] public int PlaceX;
    /// <summary> Y coordinate for placement. </summary>
    [FieldOffset(8)] public int PlaceY;
    /// <summary> Number of water Poms to place. </summary>
    [FieldOffset(12)] public int PlaceWaterCount;
    /// <summary> Number of plant Poms to place. </summary>
    [FieldOffset(16)] public int PlacePlantCount;
    /// <summary> Number of fire Poms to place. </summary>
    [FieldOffset(20)] public int PlaceFireCount;

    // Movement
    /// <summary> Guid of the Pom to move. </summary>
    [FieldOffset(4)] public Guid MovePomId;
    /// <summary> Target X coordinate for movement. </summary>
    [FieldOffset(20)] public int MoveToX;
    /// <summary> Target Y coordinate for movement. </summary>
    [FieldOffset(24)] public int MoveToY;
    /// <summary> Indicates if a water route should be used. </summary>
    [FieldOffset(28)] public bool MoveWaterRoute;

    // Fighting
    /// <summary> Guid of the target player to fight. </summary>
    [FieldOffset(4)] public Guid FightTargetId;
    /// <summary> X coordinate for fighting. </summary>
    [FieldOffset(20)] public int FightX;
    /// <summary> Y coordinate for fighting. </summary>
    [FieldOffset(24)] public int FightY;
}
