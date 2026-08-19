using PomomonAI.MCTS;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private void GenerateMovementMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        int myBerries =
            playerId == Player.PlayerId ? Player.OwnedBerries : GetPlayer(playerId).OwnedBerries;
        int waterRouteCost = WaterRouteToll;

        for (int i = 0; i < PomCount; i++)
        {
            ref var pom = ref Poms[i];
            if (pom.OwnerId == playerId && !pom.ActedThisPhase)
            {
                int availableCount = 0;
                for (int k = i; k < PomCount; k++)
                {
                    if (
                        Poms[k].OwnerId == playerId
                        && !Poms[k].ActedThisPhase
                        && Poms[k].X == pom.X
                        && Poms[k].Y == pom.Y
                        && Poms[k].Type == pom.Type
                    )
                        availableCount++;
                }

                if (
                    SimGameState.NeighborMap != null
                    && SimGameState.NeighborMap.TryGetValue((pom.X, pom.Y), out var neighbors)
                    && neighbors != null
                )
                {
                    for (int n = 0; n < neighbors.Length; n++)
                    {
                        bool isWater =
                            SimGameState.WaterRouteMap != null
                            && SimGameState.WaterRouteMap.Contains(
                                ((pom.X, pom.Y), (neighbors[n].X, neighbors[n].Y))
                            );

                        bool routePaid = false;
                        if (
                            isWater
                            && SimGameState.WaterRouteIdMap.TryGetValue(
                                ((pom.X, pom.Y), (neighbors[n].X, neighbors[n].Y)),
                                out int routeId
                            )
                        )
                        {
                            routePaid = IsWaterRoutePaid(playerId, routeId);
                        }

                        if (isWater && !routePaid && myBerries < waterRouteCost)
                            continue;

                        // Check team Pom capacity for the target territory
                        int maxCapacity = 5;
                        if (
                            SimGameState.TileTypeMap != null
                            && SimGameState.TileTypeMap.TryGetValue(
                                (neighbors[n].X, neighbors[n].Y),
                                out var tileType
                            )
                        )
                        {
                            if (config?.Match?.MaxPoms != null && config.Match.MaxPoms.TryGetValue(tileType, out var limit))
                            {
                                maxCapacity = limit;
                            }
                        }

                        int myPomsOnTarget = 0;
                        for (int p = 0; p < PomCount; p++)
                        {
                            if (Poms[p].OwnerId == playerId && Poms[p].X == neighbors[n].X && Poms[p].Y == neighbors[n].Y)
                            {
                                myPomsOnTarget++;
                            }
                        }

                        int maxAllowed = Math.Min(availableCount, maxCapacity - myPomsOnTarget);
                        if (maxAllowed > 0)
                        {
                            if (count >= buffer.Length)
                                return;

                            buffer[count++] = new Action
                            {
                                Type = ActionType.Movement,
                                MoveFromX = pom.X,
                                MoveFromY = pom.Y,
                                MovePomType = pom.Type,
                                MoveCount = maxAllowed,
                                MoveToX = neighbors[n].X,
                                MoveToY = neighbors[n].Y,
                                MoveWaterRoute = isWater,
                            };
                        }
                    }
                }

                // "Stay" actions
                if (availableCount > 0)
                {
                    if (count < buffer.Length)
                    {
                        buffer[count++] = new Action
                        {
                            Type = ActionType.Movement,
                            MoveFromX = pom.X,
                            MoveFromY = pom.Y,
                            MovePomType = pom.Type,
                            MoveCount = availableCount,
                            MoveToX = pom.X,
                            MoveToY = pom.Y,
                            MoveWaterRoute = false,
                        };
                    }
                }

                break;
            }
        }
    }
}
