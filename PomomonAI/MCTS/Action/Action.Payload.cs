using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.MCTS;

public partial struct Action
{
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
                                state.Poms[i].OwnerId == state.Player.PlayerId &&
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
                    }
                }
                return fightData;

            default:
                throw new InvalidOperationException($"Cannot aggregate actions for phase: {phase}");
        }
    }

}
