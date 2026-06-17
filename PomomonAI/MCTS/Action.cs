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
public struct Action : IEquatable<Action>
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
    /// <summary> ID of the Pom being moved. </summary>
    [FieldOffset(4)] public Guid MovePomId;
    /// <summary> Destination X coordinate for movement. </summary>
    [FieldOffset(20)] public int MoveToX;
    /// <summary> Destination Y coordinate for movement. </summary>
    [FieldOffset(24)] public int MoveToY;
    /// <summary> Whether this move is a water route. </summary>
    [FieldOffset(28)] public bool MoveWaterRoute;

    // Fighting
    /// <summary> Target player ID for the fight. </summary>
    [FieldOffset(4)] public Guid FightTargetId;
    /// <summary> X coordinate of the combat territory. </summary>
    [FieldOffset(20)] public int FightX;
    /// <summary> Y coordinate of the combat territory. </summary>
    [FieldOffset(24)] public int FightY;

    /// <summary>
    /// Converts the action to its corresponding data payload based on the phase.
    /// </summary>
    public readonly object? ToPayload(PhaseType phase, in State.SimGameState state)
    {
        switch (phase)
        {
            case PhaseType.PLACEMENT_PHASE:
                var placementData = new PomPlacementData { Placements = new List<PlacementEntry>() };
                if (Type == ActionType.Placement)
                {
                    placementData.Placements.Add(new PlacementEntry
                    {
                        X = PlaceX,
                        Y = PlaceY,
                        Amount = new PomAmount
                        {
                            Water = PlaceWaterCount,
                            Plant = PlacePlantCount,
                            Fire = PlaceFireCount
                        }
                    });
                }
                return placementData;

            case PhaseType.MOVEMENT_PHASE:
                var movementData = new PomMovementData { Moves = new List<MoveEntry>() };
                if (Type == ActionType.Movement)
                {
                    int fromX = 0;
                    int fromY = 0;
                    for (int i = 0; i < state.PomCount; i++)
                    {
                        if (state.Poms[i].PomId == MovePomId)
                        {
                            fromX = state.Poms[i].X;
                            fromY = state.Poms[i].Y;
                            break;
                        }
                    }

                    movementData.Moves.Add(new MoveEntry
                    {
                        PomId = MovePomId,
                        From = new Coordinate { X = fromX, Y = fromY },
                        To = new Coordinate { X = MoveToX, Y = MoveToY },
                        WaterRoute = MoveWaterRoute
                    });
                }
                return movementData;

            case PhaseType.FIGHT_PHASE:
                var fightData = new PomFightData { Attacks = new List<FightRequestEntry>() };
                if (Type == ActionType.Fighting)
                {
                    fightData.Attacks.Add(new FightRequestEntry
                    {
                        Target = FightTargetId,
                        X = FightX,
                        Y = FightY
                    });
                }
                return fightData;

            default:
                return null;
        }
    }

    /// <inheritdoc />
    public bool Equals(Action other)
    {
        if (Type != other.Type) return false;
        switch (Type)
        {
            case ActionType.Placement:
                return PlaceX == other.PlaceX
                    && PlaceY == other.PlaceY
                    && PlaceWaterCount == other.PlaceWaterCount
                    && PlacePlantCount == other.PlacePlantCount
                    && PlaceFireCount == other.PlaceFireCount;
            case ActionType.Movement:
                return MovePomId == other.MovePomId
                    && MoveToX == other.MoveToX
                    && MoveToY == other.MoveToY
                    && MoveWaterRoute == other.MoveWaterRoute;
            case ActionType.Fighting:
                return FightTargetId == other.FightTargetId
                    && FightX == other.FightX
                    && FightY == other.FightY;
            default:
                return true;
        }
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Action other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        HashCode hash = new HashCode();
        hash.Add(Type);
        switch (Type)
        {
            case ActionType.Placement:
                hash.Add(PlaceX);
                hash.Add(PlaceY);
                hash.Add(PlaceWaterCount);
                hash.Add(PlacePlantCount);
                hash.Add(PlaceFireCount);
                break;
            case ActionType.Movement:
                hash.Add(MovePomId);
                hash.Add(MoveToX);
                hash.Add(MoveToY);
                hash.Add(MoveWaterRoute);
                break;
            case ActionType.Fighting:
                hash.Add(FightTargetId);
                hash.Add(FightX);
                hash.Add(FightY);
                break;
        }
        return hash.ToHashCode();
    }
}
