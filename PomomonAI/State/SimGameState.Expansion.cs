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
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer
    )
    {
        int count = 0;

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

        if (count == 0 && buffer.Length > 0)
        {
            buffer[count++] = new Action { Type = ActionType.None };
        }

        return count;
    }

    private void GeneratePlacementMoves(
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        int myBerries =
            Player.PlayerId == playerId
                ? Player.OwnedBerries
                : GetEnemyBerries(playerId);

        int costWater = config.Poms.TryGetValue(PomType.WATER, out var wStats) ? wStats.Cost : 2;
        int costPlant = config.Poms.TryGetValue(PomType.PLANT, out var pStats) ? pStats.Cost : 3;
        int costFire = config.Poms.TryGetValue(PomType.FIRE, out var fStats) ? fStats.Cost : 4;

        if (costWater <= 0)
            costWater = 2;
        if (costPlant <= 0)
            costPlant = 3;
        if (costFire <= 0)
            costFire = 4;

        for (int i = 0; i < TerritoryCount; i++)
        {
            ref var territory = ref Territories[i];
            if (territory.OwnerId == playerId)
            {
                int remainingCapacity = 5;
                if (SimGameState.TileTypeMap != null && SimGameState.TileTypeMap.TryGetValue((territory.X, territory.Y), out var tileType))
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
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        int myBerries =
            playerId == Player.PlayerId ? Player.OwnedBerries : GetEnemyBerries(playerId);
        int waterToll = config.Economy.Cost.WaterRoutes;

        for (int i = 0; i < PomCount; i++)
        {
            ref var pom = ref Poms[i];
            if (pom.OwnerId == playerId)
            {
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

                        if (isWater && myBerries < waterToll)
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

                        if (myPomsOnTarget >= maxCapacity)
                            continue;

                        if (count >= buffer.Length)
                            return;

                        buffer[count++] = new Action
                        {
                            Type = ActionType.Movement,
                            MovePomId = pom.PomId,
                            MoveToX = neighbors[n].X,
                            MoveToY = neighbors[n].Y,
                            MoveWaterRoute = isWater,
                        };
                    }
                }
            }
        }
    }

    private void GenerateFightMoves(
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        for (int i = 0; i < PomCount; i++)
        {
            ref var myPom = ref Poms[i];
            if (myPom.OwnerId != playerId)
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
                    enemyPom.OwnerId != Guid.Empty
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

    private int GetEnemyBerries(Guid playerId)
    {
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].PlayerId == playerId)
                return Enemies[i].OwnedBerries;
        }
        return 0;
    }
}
