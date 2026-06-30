using System.Runtime.InteropServices;
using PomomonShared.Models;

namespace PomomonAI.MCTS;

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
public partial struct Action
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
    /// <summary> The type of Poms to move. </summary>
    [FieldOffset(12)] public PomType MovePomType;
    /// <summary> How many Poms of that type to move. </summary>
    [FieldOffset(16)] public int MoveCount;
    /// <summary> Origin X coordinate. </summary>
    [FieldOffset(4)] public int MoveFromX;
    /// <summary> Origin Y coordinate. </summary>
    [FieldOffset(8)] public int MoveFromY;
    /// <summary> Destination X coordinate for movement. </summary>
    [FieldOffset(20)] public int MoveToX;
    /// <summary> Destination Y coordinate for movement. </summary>
    [FieldOffset(24)] public int MoveToY;
    /// <summary> Whether this move is a water route. </summary>
    [FieldOffset(28)] public bool MoveWaterRoute;

    // Fighting
    /// <summary> Target player ID for the fight. </summary>
    [FieldOffset(4)] public short FightTargetId;
    /// <summary> X coordinate of the combat territory. </summary>
    [FieldOffset(20)] public int FightX;
    /// <summary> Y coordinate of the combat territory. </summary>
    [FieldOffset(24)] public int FightY;
}
