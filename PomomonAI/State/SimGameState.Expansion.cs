using PomomonAI.DUCT;
using PomomonShared.Models;
using Action = PomomonAI.DUCT.Action;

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
                GenerateMovementMoves(playerId, buffer, ref count);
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

        int maxX = SimGameState.TileTypeMap != null ? SimGameState.TileTypeMap.GetLength(0) : 0;
        int maxY = SimGameState.TileTypeMap != null ? SimGameState.TileTypeMap.GetLength(1) : 0;
        int maxTiles = maxX * maxY;
        Span<int> currentPomsCount = maxTiles <= 16384 ? stackalloc int[maxTiles] : new int[maxTiles];
        currentPomsCount.Clear();

        if (maxX > 0 && maxY > 0)
        {
            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].X >= 0 && Poms[i].X < maxX && Poms[i].Y >= 0 && Poms[i].Y < maxY)
                {
                    currentPomsCount[Poms[i].Y * maxX + Poms[i].X]++;
                }
            }
        }

        for (int i = 0; i < TerritoryCount; i++)
        {
            ref var territory = ref Territories[i];
            if (territory.OwnerId == playerId)
            {
                int remainingCapacity = 5;
                if (maxX > 0 && maxY > 0 && territory.X >= 0 && territory.X < maxX && territory.Y >= 0 && territory.Y < maxY)
                {
                    var tileType = SimGameState.TileTypeMap![territory.X, territory.Y];
                    int maxCapacity = 5;
                    if (config?.Match?.MaxPoms != null && config.Match.MaxPoms.TryGetValue(tileType, out var limit))
                    {
                        maxCapacity = limit;
                    }

                    int currentPoms = currentPomsCount[territory.Y * maxX + territory.X];
                    remainingCapacity = maxCapacity - currentPoms;
                }

                if (remainingCapacity <= 0)
                    continue;

                // Generate some basic combinations of placements that fit within the budget.
                // To prevent too many combinations, we just generate single type placements up to max affordable.

                // Water
                int maxWater = Math.Min(myBerries / costWater, remainingCapacity);
                if (maxWater > 0 && count < buffer.Length)
                {
                    buffer[count++] = new Action
                    {
                        Type = ActionType.Placement,
                        PlaceX = territory.X,
                        PlaceY = territory.Y,
                        PlaceWaterCount = maxWater,
                        PlacePlantCount = 0,
                        PlaceFireCount = 0,
                    };
                }

                // Plant
                int maxPlant = Math.Min(myBerries / costPlant, remainingCapacity);
                if (maxPlant > 0 && count < buffer.Length)
                {
                    buffer[count++] = new Action
                    {
                        Type = ActionType.Placement,
                        PlaceX = territory.X,
                        PlaceY = territory.Y,
                        PlaceWaterCount = 0,
                        PlacePlantCount = maxPlant,
                        PlaceFireCount = 0,
                    };
                }

                // Fire
                int maxFire = Math.Min(myBerries / costFire, remainingCapacity);
                if (maxFire > 0 && count < buffer.Length)
                {
                    buffer[count++] = new Action
                    {
                        Type = ActionType.Placement,
                        PlaceX = territory.X,
                        PlaceY = territory.Y,
                        PlaceWaterCount = 0,
                        PlacePlantCount = 0,
                        PlaceFireCount = maxFire,
                    };
                }
            }
        }
    }

    private void GenerateMovementMoves(
        Guid playerId,
        Span<Action> buffer,
        ref int count
    )
    {
        for (int i = 0; i < PomCount; i++)
        {
            ref var pom = ref Poms[i];
            if (pom.OwnerId == playerId)
            {
                if (
                    SimGameState.NeighborMap != null
                    && pom.X >= 0
                    && pom.Y >= 0
                    && pom.X < SimGameState.NeighborMap.GetLength(0)
                    && pom.Y < SimGameState.NeighborMap.GetLength(1)
                )
                {
                    var neighbors = SimGameState.NeighborMap[pom.X, pom.Y];
                    if (neighbors != null)
                    {
                        for (int n = 0; n < neighbors.Length; n++)
                        {
                            int maxX = SimGameState.NeighborMap.GetLength(0);
                            int currentIdx = pom.Y * maxX + pom.X;
                            int neighborIdx = neighbors[n].Y * maxX + neighbors[n].X;
                            bool isWater = SimGameState.WaterRouteMap != null
                                && currentIdx >= 0 && currentIdx < SimGameState.WaterRouteMap.GetLength(0)
                                && neighborIdx >= 0 && neighborIdx < SimGameState.WaterRouteMap.GetLength(1)
                                && SimGameState.WaterRouteMap[currentIdx, neighborIdx];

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
            if (myPom.OwnerId == playerId)
            {
                // Check all other poms to find an enemy on the same tile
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
                        bool exists = false;
                        for (int k = 0; k < count; k++)
                        {
                            if (buffer[k].Type == ActionType.Fighting &&
                                buffer[k].FightTargetId == enemyPom.OwnerId &&
                                buffer[k].FightX == myPom.X &&
                                buffer[k].FightY == myPom.Y)
                            {
                                exists = true;
                                break;
                            }
                        }
                        if (exists)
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
