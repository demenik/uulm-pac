using PomomonShared.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Helper class to parse and validate board configurations.
    /// </summary>
    public static class BoardConfigValidator
    {
        /// <summary>
        /// Deserializes the JSON string and fully validates the board state, including graph building.
        /// </summary>
        public static BoardConfig ParseAndValidate(string jsonString)
        {
            var config = jsonString.FromJson<BoardConfig>();
            if (config == null || config.Tiles.Count <= 0)
                throw new InvalidDataException("The board config is empty or invalid.");

            foreach (var tile in config.Tiles)
            {
                ValidateAndAddTile(config, tile);
            }

            ValidateRequiredTiles(config);
            BuildGraphEdges(config);
            ValidateReachability(config);
            ValidateTerrainNeighbors(config);

            return config;
        }

        private static void ValidateTerrainNeighbors(BoardConfig board)
        {
            foreach (var kvp in board.TileMap)
            {
                var coord = kvp.Key;
                var tile = kvp.Value;
                var sameTerrainCount = 0;

                foreach (var neighborCoord in board.GraphEdges[coord])
                {
                    if (board.TileMap.TryGetValue(neighborCoord, out var neighborTile))
                    {
                        if (neighborTile.Terrain == tile.Terrain)
                        {
                            sameTerrainCount++;
                        }
                    }
                }

                if (sameTerrainCount > 2)
                    throw new InvalidDataException(
                        $"Tile at {coord} has {sameTerrainCount} neighbors with the same terrain type ({tile.Terrain}), but max 2 are allowed."
                    );
            }
        }

        private static void ValidateAndAddTile(BoardConfig board, Tile tile)
        {
            var coord = (tile.X, tile.Y);
            if (board.TileMap.ContainsKey(coord))
                throw new InvalidDataException($"Duplicate tile found at coordinate {coord}.");

            board.TileMap[coord] = tile;
            board.GraphEdges[coord] = new List<(int x, int y)>();
        }

        private static void ValidateRequiredTiles(BoardConfig board)
        {
            int startFieldCount = board.TileMap.Values.Count(t => t.Type == TileType.STARTFIELD);
            if (startFieldCount < 2 || startFieldCount > 6)
                throw new InvalidDataException(
                    $"The board must contain between 2 and 6 STARTFIELDs, but found {startFieldCount}."
                );

            if (!board.TileMap.Values.Any(t => t.Type == TileType.ARENA))
                throw new InvalidDataException("The board must contain at least one ARENA.");
        }

        private static void BuildGraphEdges(BoardConfig board)
        {
            var directions = new (int dx, int dy)[]
            {
                (1, 0),
                (1, -1),
                (0, -1),
                (-1, 0),
                (-1, 1),
                (0, 1),
            };

            foreach (var coord in board.TileMap.Keys)
            {
                foreach (var dir in directions)
                {
                    var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                    if (board.TileMap.ContainsKey(neighbor))
                    {
                        board.GraphEdges[coord].Add(neighbor);
                    }
                }
            }

            var usedWaterFields = new HashSet<(int x, int y)>();

            foreach (var route in board.WaterRoutes)
            {
                if (route.Count < 2)
                    throw new InvalidDataException(
                        "A water route must contain at least 2 coordinates."
                    );

                var start = route[0];
                var end = route[^1];

                // Verify that the route is the shortest path (hex distance)
                int dx = start.X - end.X;
                int dy = start.Y - end.Y;
                int distance = (Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dx + dy)) / 2;

                if (route.Count - 1 != distance)
                {
                    throw new InvalidDataException(
                        $"Water route from ({start.X},{start.Y}) to ({end.X},{end.Y}) is not the shortest path. " +
                        $"Expected {distance} steps, but found {route.Count - 1}."
                    );
                }

                // Verify that each step in the route is actually connected
                for (int i = 1; i < route.Count; i++)
                {
                    var prev = route[i - 1];
                    var curr = route[i];
                    int stepDx = prev.X - curr.X;
                    int stepDy = prev.Y - curr.Y;
                    int stepDist = (Math.Abs(stepDx) + Math.Abs(stepDy) + Math.Abs(stepDx + stepDy)) / 2;

                    if (stepDist != 1)
                    {
                        throw new InvalidDataException(
                            $"Water route from ({start.X},{start.Y}) to ({end.X},{end.Y}) has a gap between ({prev.X},{prev.Y}) and ({curr.X},{curr.Y})."
                        );
                    }
                }

                // Intermediate steps must be water (not in TileMap) and unique
                for (int i = 1; i < route.Count - 1; i++)
                {
                    var mid = route[i];
                    var midCord = (mid.X, mid.Y);

                    if (board.TileMap.ContainsKey(midCord))
                        throw new InvalidDataException(
                            $"Water route from ({start.X},{start.Y}) to ({end.X},{end.Y}) passes through a land tile at {midCord}."
                        );

                    if (!usedWaterFields.Add(midCord))
                        throw new InvalidDataException(
                            $"Water field at {midCord} is used in multiple water routes."
                        );
                }

                var startCord = (start.X, start.Y);
                var endCord = (end.X, end.Y);

                if (board.TileMap.ContainsKey(startCord) && board.TileMap.ContainsKey(endCord))
                {
                    board.GraphEdges[startCord].Add(endCord);
                    board.GraphEdges[endCord].Add(startCord);
                }
                else
                {
                    throw new InvalidDataException(
                        $"Invalid water route. Start: {startCord}, End: {endCord}"
                    );
                }
            }

            // Every area must have at least one neighbor (Section 2.5)
            foreach (var kvp in board.GraphEdges)
            {
                if (kvp.Value.Count == 0)
                    throw new InvalidDataException(
                        $"Tile at {kvp.Key} has no neighbors, but must have at least one."
                    );
            }
        }

        private static void ValidateReachability(BoardConfig board)
        {
            if (board.TileMap.Count == 0)
                return;

            var startNode = board.TileMap.Keys.First();
            var visited = new HashSet<(int x, int y)> { startNode };
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue(startNode);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var neighbor in board.GraphEdges[current])
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (visited.Count != board.TileMap.Count)
                throw new InvalidDataException(
                    $"Board contains isolated tiles! Reachable: {visited.Count}, Total: {board.TileMap.Count}."
                );
        }
    }
}
