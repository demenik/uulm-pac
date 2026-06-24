using PomomonAI.MCTS;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;
using PomomonAI.Tools;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Generates possible actions for the given state and player into the provided buffer.
    /// Returns the number of actions generated.
    /// </summary>
    public int GetPossibleMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer
    )
    {
        int count = 0;

        bool passed = Player.PlayerId == playerId ? Player.PassedThisPhase : false;
        if (!passed)
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                if (Enemies[i].PlayerId == playerId)
                {
                    passed = Enemies[i].PassedThisPhase;
                    break;
                }
            }
        }

        if (passed)
            return 0;

        if (buffer.Length > 0)
            buffer[count++] = new Action { Type = ActionType.None };

        switch (CurrentPhase)
        {
            case PhaseType.PLACEMENT_PHASE:
                GeneratePlacementMoves(playerId, config, buffer, ref count);
                break;
            case PhaseType.MOVEMENT_PHASE:
                GenerateMovementMoves(playerId, config, buffer, ref count);
                break;
            case PhaseType.FIGHT_PHASE:
                GenerateFightMoves(playerId, config, buffer, ref count);
                break;
        }

        return count;
    }

    private void GeneratePlacementMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        int myBerries =
            Player.PlayerId == playerId
                ? Player.OwnedBerries
                : GetEnemyBerries(playerId);

        int costWater = CostWater;
        int costPlant = CostPlant;
        int costFire = CostFire;

        for (int i = 0; i < TerritoryCount; i++)
        {
            ref var territory = ref Territories[i];
            if (territory.OwnerId == playerId)
            {
                int remainingCapacity = 5;
                var tileType = territory.TileType;
                {
                    int maxCapacity = 5;
                    if (config?.Match?.MaxPoms != null && config.Match.MaxPoms.TryGetValue(tileType, out var limit))
                    {
                        maxCapacity = limit;
                    }

                    int currentPoms = 0;
                    for (int p = 0; p < PomCount; p++)
                    {
                        if (Poms[p].X == territory.X && Poms[p].Y == territory.Y)
                        {
                            currentPoms++;
                        }
                    }
                    remainingCapacity = maxCapacity - currentPoms;
                }

                if (remainingCapacity <= 0)
                    continue;

                int globalRemaining = Poms.Length - PomCount;
                if (globalRemaining <= 0)
                {
                    Log.Warning("No space left in the global Pom buffer. This will cause MCTS inaccuracy!");
                    continue;
                }
                remainingCapacity = Math.Min(remainingCapacity, globalRemaining);

                // Water
                int maxWater = Math.Min(myBerries / costWater, remainingCapacity);
                for (int c = 1; c <= maxWater && count < buffer.Length; c++)
                {
                    buffer[count++] = new Action
                    {
                        Type = ActionType.Placement,
                        PlaceX = territory.X,
                        PlaceY = territory.Y,
                        PlaceWaterCount = c,
                        PlacePlantCount = 0,
                        PlaceFireCount = 0,
                    };
                }

                // Plant
                int maxPlant = Math.Min(myBerries / costPlant, remainingCapacity);
                for (int c = 1; c <= maxPlant && count < buffer.Length; c++)
                {
                    buffer[count++] = new Action
                    {
                        Type = ActionType.Placement,
                        PlaceX = territory.X,
                        PlaceY = territory.Y,
                        PlaceWaterCount = 0,
                        PlacePlantCount = c,
                        PlaceFireCount = 0,
                    };
                }

                // Fire
                int maxFire = Math.Min(myBerries / costFire, remainingCapacity);
                for (int c = 1; c <= maxFire && count < buffer.Length; c++)
                {
                    buffer[count++] = new Action
                    {
                        Type = ActionType.Placement,
                        PlaceX = territory.X,
                        PlaceY = territory.Y,
                        PlaceWaterCount = 0,
                        PlacePlantCount = 0,
                        PlaceFireCount = c,
                    };
                }
            }
        }
    }

    private void GenerateMovementMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        int myBerries =
            playerId == Player.PlayerId ? Player.OwnedBerries : GetEnemyBerries(playerId);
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
                            routePaid = IsWaterRoutePaid(routeId);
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

    private void GenerateFightMoves(
        short playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        for (int i = 0; i < PomCount; i++)
        {
            ref var myPom = ref Poms[i];
            if (myPom.OwnerId != playerId || myPom.ActedThisPhase)
                continue;

            // Only process the first Pom of our player on this tile to avoid duplicate actions
            bool tileAlreadyProcessed = false;
            for (int k = 0; k < i; k++)
            {
                if (Poms[k].OwnerId == playerId && Poms[k].X == myPom.X && Poms[k].Y == myPom.Y)
                {
                    tileAlreadyProcessed = true;
                    break;
                }
            }
            if (tileAlreadyProcessed)
                continue;

            for (int j = 0; j < PomCount; j++)
            {
                ref var enemyPom = ref Poms[j];
                if (
                    enemyPom.OwnerId != -1
                    && enemyPom.OwnerId != playerId
                    && enemyPom.X == myPom.X
                    && enemyPom.Y == myPom.Y
                )
                {
                    // Only process the first Pom of this specific enemy player on this tile
                    bool enemyAlreadyProcessed = false;
                    for (int k = 0; k < j; k++)
                    {
                        if (Poms[k].OwnerId == enemyPom.OwnerId && Poms[k].X == enemyPom.X && Poms[k].Y == enemyPom.Y)
                        {
                            enemyAlreadyProcessed = true;
                            break;
                        }
                    }
                    if (enemyAlreadyProcessed)
                        continue;

                    if (count >= buffer.Length)
                        return;

                    buffer[count++] = new Action
                    {
                        Type = ActionType.Fighting,
                        FightTargetId = enemyPom.OwnerId,
                        FightX = myPom.X,
                        FightY = myPom.Y,
                    };
                }
            }
        }
    }

    private int GetEnemyBerries(short playerId)
    {
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].PlayerId == playerId)
                return Enemies[i].OwnedBerries;
        }
        return 0;
    }
}
