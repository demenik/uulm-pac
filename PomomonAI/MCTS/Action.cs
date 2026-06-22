using System.Runtime.InteropServices;
using PomomonAI.State;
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

    /// <summary>
    /// Aggregates a sequence of actions into a single data payload based on the phase.
    /// </summary>
    /// <returns>A standard-compliant DTO (Data Transfer Object) that can be sent directly to the server.</returns>
    public static object AggregateToPayload(
        IEnumerable<Action> actions,
        PhaseType phase,
        in SimGameState state,
        State.GuidMapper mapper
    )
    {
        switch (phase)
        {
            case PhaseType.PLACEMENT_PHASE:
                var placementData = new PomPlacementData { Placements = new List<PlacementEntry>() };
                var groupedPlacements = new Dictionary<(int X, int Y), PomAmount>();

                foreach (var action in actions)
                {
                    if (action.Type == ActionType.Placement)
                    {
                        var key = (action.PlaceX, action.PlaceY);
                        if (!groupedPlacements.TryGetValue(key, out var amount))
                        {
                            amount = new PomAmount { Water = 0, Plant = 0, Fire = 0 };
                            groupedPlacements[key] = amount;
                        }

                        amount.Water += action.PlaceWaterCount;
                        amount.Plant += action.PlacePlantCount;
                        amount.Fire += action.PlaceFireCount;
                    }
                }

                foreach (var kvp in groupedPlacements)
                {
                    placementData.Placements.Add(new PlacementEntry
                    {
                        X = kvp.Key.X,
                        Y = kvp.Key.Y,
                        Amount = kvp.Value
                    });
                }
                return placementData;

            case PhaseType.MOVEMENT_PHASE:
                var movementData = new PomMovementData { Moves = new List<MoveEntry>() };
                bool[] assignedPoms = new bool[state.PomCount];

                foreach (var action in actions)
                {
                    if (action.Type == ActionType.Movement)
                    {
                        if (action.MoveFromX == action.MoveToX && action.MoveFromY == action.MoveToY)
                            continue;

                        int assignedCount = 0;
                        for (int i = 0; i < state.PomCount && assignedCount < action.MoveCount; i++)
                        {
                            if (!assignedPoms[i] &&
                                state.Poms[i].X == action.MoveFromX &&
                                state.Poms[i].Y == action.MoveFromY &&
                                state.Poms[i].Type == action.MovePomType)
                            {
                                assignedPoms[i] = true;
                                assignedCount++;

                                movementData.Moves.Add(
                                    new MoveEntry
                                    {
                                        PomId = mapper.GetGuid(state.Poms[i].PomId),
                                        From = new Coordinate { X = action.MoveFromX, Y = action.MoveFromY },
                                        To = new Coordinate { X = action.MoveToX, Y = action.MoveToY },
                                        WaterRoute = action.MoveWaterRoute
                                    }
                                );
                            }
                        }
                    }
                }
                return movementData;

            case PhaseType.FIGHT_PHASE:
                var fightData = new PomFightData { Attacks = new List<FightRequestEntry>() };
                foreach (var action in actions)
                {
                    if (action.Type == ActionType.Fighting)
                    {
                        fightData.Attacks.Add(new FightRequestEntry
                        {
                            Target = mapper.GetGuid(action.FightTargetId),
                            X = action.FightX,
                            Y = action.FightY
                        });
                        break;
                    }
                }
                return fightData;

            default:
                throw new InvalidOperationException($"Cannot aggregate actions for phase: {phase}");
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
                return MoveFromX == other.MoveFromX
                    && MoveFromY == other.MoveFromY
                    && MovePomType == other.MovePomType
                    && MoveCount == other.MoveCount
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
                hash.Add(MoveFromX);
                hash.Add(MoveFromY);
                hash.Add(MovePomType);
                hash.Add(MoveCount);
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
