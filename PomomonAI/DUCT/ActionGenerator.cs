using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.DUCT;

/// <summary>
/// Generates deterministic, allocation-free moves for the MCTS expansion phase.
/// </summary>
public static class ActionGenerator
{
    /// <summary>
    /// Generates possible actions for the given state and player into the provided buffer.
    /// Returns the number of actions generated.
    /// </summary>
    public static int GetPossibleMoves(
        ref State.SimGameState state,
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer
    )
    {
        int count = 0;

        switch (state.CurrentPhase)
        {
            case PhaseType.PLACEMENT_PHASE:
                GeneratePlacementMoves(ref state, playerId, config, buffer, ref count);
                break;
            case PhaseType.MOVEMENT_PHASE:
                GenerateMovementMoves(ref state, playerId, buffer, ref count);
                break;
            case PhaseType.FIGHT_PHASE:
                GenerateFightMoves(ref state, playerId, config, buffer, ref count);
                break;
        }

        if (count == 0 && buffer.Length > 0)
        {
            buffer[count++] = new Action { Type = ActionType.None };
        }

        return count;
    }

    private static void GeneratePlacementMoves(
        ref SimGameState state,
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        int myBerries =
            state.Player.PlayerId == playerId
                ? state.Player.OwnedBerries
                : GetEnemyBerries(ref state, playerId);

        int costWater = config.Poms.TryGetValue(PomType.WATER, out var wStats) ? wStats.Cost : 2;
        int costPlant = config.Poms.TryGetValue(PomType.PLANT, out var pStats) ? pStats.Cost : 3;
        int costFire = config.Poms.TryGetValue(PomType.FIRE, out var fStats) ? fStats.Cost : 4;

        if (costWater <= 0)
            costWater = 2;
        if (costPlant <= 0)
            costPlant = 3;
        if (costFire <= 0)
            costFire = 4;

        for (int i = 0; i < state.TerritoryCount; i++)
        {
            ref var territory = ref state.Territories[i];
            if (territory.OwnerId == playerId)
            {
                // Generate some basic combinations of placements that fit within the budget.
                // To prevent too many combinations, we just generate single type placements up to max affordable.

                // Water
                int maxWater = myBerries / costWater;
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
                int maxPlant = myBerries / costPlant;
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
                int maxFire = myBerries / costFire;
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

    private static void GenerateMovementMoves(
        ref SimGameState state,
        Guid playerId,
        Span<Action> buffer,
        ref int count
    )
    {
        for (int i = 0; i < state.PomCount; i++)
        {
            ref var pom = ref state.Poms[i];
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
                            if (count >= buffer.Length)
                                return;

                            buffer[count++] = new Action
                            {
                                Type = ActionType.Movement,
                                MovePomId = pom.PomId,
                                MoveToX = neighbors[n].X,
                                MoveToY = neighbors[n].Y,
                                MoveWaterRoute = false,
                            };
                        }
                    }
                }
            }
        }
    }

    private static void GenerateFightMoves(
        ref SimGameState state,
        Guid playerId,
        MatchConfig config,
        Span<Action> buffer,
        ref int count
    )
    {
        for (int i = 0; i < state.PomCount; i++)
        {
            ref var myPom = ref state.Poms[i];
            if (myPom.OwnerId == playerId)
            {
                // Check all other poms to find an enemy on the same tile
                for (int j = 0; j < state.PomCount; j++)
                {
                    ref var enemyPom = ref state.Poms[j];
                    if (
                        enemyPom.OwnerId != Guid.Empty
                        && enemyPom.OwnerId != playerId
                        && enemyPom.X == myPom.X
                        && enemyPom.Y == myPom.Y
                    )
                    {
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

    private static int GetEnemyBerries(ref SimGameState state, Guid playerId)
    {
        for (int i = 0; i < state.EnemyCount; i++)
        {
            if (state.Enemies[i].PlayerId == playerId)
                return state.Enemies[i].OwnedBerries;
        }
        return 0;
    }
}
