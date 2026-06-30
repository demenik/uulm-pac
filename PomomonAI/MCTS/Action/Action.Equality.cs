namespace PomomonAI.MCTS;

public partial struct Action : IEquatable<Action>
{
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

