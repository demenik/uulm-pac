using PomomonAI.MCTS;
using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Attempts to generate a single random valid movement action for the given player.
    /// Selects a random Pom owned by the player and tries to move it to a random valid neighbor, respecting territory limits and water route tolls.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player taking the action.</param>
    /// <param name="config">The match configuration containing cost limits.</param>
    /// <param name="boardConfig">The board configuration containing neighbor connections.</param>
    /// <param name="random">The random number generator to use.</param>
    /// <param name="action">The generated movement action, if successful.</param>
    /// <returns>True if a valid movement action was generated, false otherwise.</returns>
    public readonly bool TryGetRandomMovementAction(
        short playerId,
        MatchConfig config,
        BoardConfig boardConfig,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        if (GetPlayer(playerId).IsDisqualified)
            return false;

        config ??= MatchConfig.Default;
        boardConfig ??= BoardConfig.Default;
        random ??= Random.Shared;

        int remainingBerries = GetPlayer(playerId).OwnedBerries;
        int waterRouteToll = config.Economy.Cost.WaterRoutes;

        Span<int> myPomIndices = stackalloc int[PomCount];
        int myPomsCount = 0;

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId && !Poms[i].ActedThisPhase)
                myPomIndices[myPomsCount++] = i;
        }

        if (myPomsCount == 0)
            return false;

        // Shuffle poms
        for (int i = 0; i < myPomsCount; i++)
        {
            int swapIdx = i + random.Next(myPomsCount - i);
            int temp = myPomIndices[i];
            myPomIndices[i] = myPomIndices[swapIdx];
            myPomIndices[swapIdx] = temp;
        }

        for (int pIdx = 0; pIdx < myPomsCount; pIdx++)
        {
            ref var pom = ref Poms[myPomIndices[pIdx]];
            if (
                !boardConfig.GraphEdges.TryGetValue((pom.X, pom.Y), out var neighbors)
                || neighbors.Count == 0
            )
                continue;

            Span<(int x, int y)> validNeighbors = stackalloc (int, int)[neighbors.Count];
            int validCount = 0;

            foreach (var neighbor in neighbors)
            {
                if (!TileTypeMap.TryGetValue((neighbor.x, neighbor.y), out var tileType))
                    continue;

                int maxPoms = 5;
                if (
                    config.Match.MaxPoms != null
                    && config.Match.MaxPoms.TryGetValue(tileType, out var limit)
                )
                    maxPoms = limit;

                int myPomsOnTarget = 0;
                for (int p = 0; p < PomCount; p++)
                {
                    if (Poms[p].OwnerId == playerId && Poms[p].X == neighbor.x && Poms[p].Y == neighbor.y)
                        myPomsOnTarget++;
                }

                if (myPomsOnTarget >= maxPoms)
                    continue;

                bool isWater = WaterRouteMap.Contains(((pom.X, pom.Y), (neighbor.x, neighbor.y)));

                bool routePaid = false;
                if (
                    isWater
                    && WaterRouteIdMap.TryGetValue(
                        ((pom.X, pom.Y), (neighbor.x, neighbor.y)),
                        out int routeId
                    )
                )
                {
                    routePaid = IsWaterRoutePaid(routeId);
                }

                if (isWater && !routePaid && remainingBerries < waterRouteToll)
                    continue;

                validNeighbors[validCount++] = (neighbor.x, neighbor.y);
            }

            if (validCount == 0)
                continue;

            var chosenNeighbor = validNeighbors[random.Next(validCount)];
            bool chosenIsWater = WaterRouteMap.Contains(((pom.X, pom.Y), (chosenNeighbor.x, chosenNeighbor.y)));

            // Calculate max allowed for target
            int chosenMaxPoms = 5;
            if (TileTypeMap.TryGetValue((chosenNeighbor.x, chosenNeighbor.y), out var chosenTileType))
            {
                if (
                    config.Match.MaxPoms != null
                    && config.Match.MaxPoms.TryGetValue(chosenTileType, out var limit)
                )
                    chosenMaxPoms = limit;
            }
            int chosenMyPomsOnTarget = 0;
            for (int p = 0; p < PomCount; p++)
            {
                if (
                    Poms[p].OwnerId == playerId
                    && Poms[p].X == chosenNeighbor.x
                    && Poms[p].Y == chosenNeighbor.y
                )
                    chosenMyPomsOnTarget++;
            }

            int availableCount = 0;
            for (int k = 0; k < PomCount; k++)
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

            int maxAllowed = Math.Min(availableCount, chosenMaxPoms - chosenMyPomsOnTarget);
            int moveCount = maxAllowed;

            action = new MCTS.Action
            {
                Type = ActionType.Movement,
                MoveFromX = pom.X,
                MoveFromY = pom.Y,
                MovePomType = pom.Type,
                MoveCount = moveCount,
                MoveToX = chosenNeighbor.x,
                MoveToY = chosenNeighbor.y,
                MoveWaterRoute = chosenIsWater,
            };
            return true;
        }

        return false;
    }
}
