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
    Placement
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
    [FieldOffset(2)] public int PlaceX;
    /// <summary> Y coordinate for placement. </summary>
    [FieldOffset(6)] public int PlaceY;
    /// <summary> Number of water Poms to place. </summary>
    [FieldOffset(10)] public int PlaceWaterCount;
    /// <summary> Number of plant Poms to place. </summary>
    [FieldOffset(14)] public int PlacePlantCount;
    /// <summary> Number of fire Poms to place. </summary>
    [FieldOffset(18)] public int PlaceFireCount;
}
