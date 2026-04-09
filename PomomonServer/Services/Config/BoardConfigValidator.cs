using PomomonServer.Models;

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

            ValidateStartFieldExists(config);
            BuildGraphEdges(config);
            ValidateReachability(config);

            return config;
        }

        private static void ValidateAndAddTile(BoardConfig board, Tile tile)
        {
            var coord = (tile.X, tile.Y);
            if (board.TileMap.ContainsKey(coord))
                throw new InvalidDataException($"Duplicate tile found at coordinate {coord}.");

            board.TileMap[coord] = tile;
            board.GraphEdges[coord] = new List<(int x, int y)>();
        }

        private static void ValidateStartFieldExists(BoardConfig board)
        {
            if (!board.TileMap.Values.Any(t => t.Type == TileType.STARTFIELD))
                throw new InvalidDataException("The board must contain at least one STARTFIELD.");
        }

        private static void BuildGraphEdges(BoardConfig board)
        {
            var directions = new (int dx, int dy)[] { (0, 1), (1, 0), (0, -1), (-1, 0) };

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

            foreach (var route in board.WaterRoutes)
            {
                if (route.Count < 2)
                    throw new InvalidDataException(
                        "A water route must contain at least 2 coordinates."
                    );

                var startCord = (route[0].X, route[0].Y);
                var endCord = (route[^1].X, route[^1].Y);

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
