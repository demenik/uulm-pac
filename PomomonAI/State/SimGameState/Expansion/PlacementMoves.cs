using PomomonAI.MCTS;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;
using PomomonAI.Tools;

namespace PomomonAI.State;

public partial struct SimGameState
{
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
                : GetPlayer(playerId).OwnedBerries;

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
}
