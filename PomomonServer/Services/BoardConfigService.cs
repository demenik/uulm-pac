using System.Text.Json;
using PomomonServer.Models;

namespace PomomonServer.Services
{
    public class BoardConfigService
    {
        public Dictionary<(int x, int y), Tile> Tiles { get; private set; } = new();
        public Dictionary<(int x, int y), List<(int x, int y)>> GraphEdges { get; private set; } =
            new();

        // Wrapper to load config from file path
        public void LoadBoardConfig(string configPath)
        {
            string jsonString = File.ReadAllText(configPath);
            LoadBoardConfigFromJson(jsonString);
        }

        // Load board config from string
        public void LoadBoardConfigFromJson(string configString)
        {
            Tiles.Clear();
            GraphEdges.Clear();

            var config = JsonSerializer.Deserialize<BoardConfig>(configString);
            ValidateBaseConfig(config);

            foreach (var tile in config.Tiles)
            {
                ValidateAndAddTile(tile);
            }

            ValidateStartFieldExists();

            BuildGraphEdges(config);
            ValidateReachability();
        }

        private void ValidateBaseConfig(BoardConfig? config)
        {
            if (config == null || config.Tiles == null || config.Tiles.Count == 0)
            {
                throw new InvalidDataException("The board config is empty or invalid");
            }
        }

        private void ValidateAndAddTile(Tile tile)
        {
            var coord = (tile.X, tile.Y);
            if (Tiles.ContainsKey(coord))
            {
                throw new InvalidDataException(
                    $"Board validation failed: Duplicate tile found at coordinate {coord}."
                );
            }

            Tiles[coord] = tile;
            GraphEdges[coord] = new List<(int x, int y)>();
        }

        private void ValidateStartFieldExists()
        {
            if (!Tiles.Values.Any(t => t.Type == TileType.STARTFIELD))
            {
                throw new InvalidDataException(
                    "Board validation failed: The board must contain at least one STARTFIELD."
                );
            }
        }

        private void BuildGraphEdges(BoardConfig config)
        {
            var directions = new (int dx, int dy)[] { (0, 1), (1, 0), (0, -1), (-1, 0) };

            foreach (var coord in Tiles.Keys)
            {
                foreach (var dir in directions)
                {
                    var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                    if (Tiles.ContainsKey(neighbor))
                    {
                        GraphEdges[coord].Add(neighbor);
                    }
                }
            }

            foreach (var route in config.WaterRoutes)
            {
                if (route.Count < 2)
                {
                    throw new InvalidDataException(
                        "Board validation failed: A water route must contain at least 2 coordinates."
                    );
                }

                var startCord = (route[0].X, route[0].Y);
                var endCord = (route[^1].X, route[^1].Y);

                if (Tiles.ContainsKey(startCord) && Tiles.ContainsKey(endCord))
                {
                    GraphEdges[startCord].Add(endCord);
                    GraphEdges[endCord].Add(startCord);
                }
                else
                {
                    throw new InvalidDataException(
                        $"Board validation failed: The board contains an invalid water route. Start node: {startCord}, end node: {endCord}"
                    );
                }
            }
        }

        private void ValidateReachability()
        {
            if (Tiles.Count == 0)
                return;

            var startNode = Tiles.Keys.First();
            var visited = new HashSet<(int x, int y)>();
            var queue = new Queue<(int x, int y)>();

            queue.Enqueue(startNode);
            visited.Add(startNode);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                foreach (var neighbor in GraphEdges[current])
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (visited.Count != Tiles.Count)
            {
                throw new InvalidDataException(
                    $"Board validation failed: The board contains isolated tiles! Reachable: {visited.Count}, total: {Tiles.Count}."
                );
            }
        }
    }
}
