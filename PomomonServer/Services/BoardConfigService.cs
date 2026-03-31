using System.Text.Json;
using PomomonServer.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Service for loading, parsing, and validating board configurations.
    /// It also builds a graph representation of the map for reachability checks.
    /// </summary>
    public class BoardConfigService
    {
        /// <summary>
        /// Dictionary of all tiles indexed by their (x, y) coordinates.
        /// </summary>
        public Dictionary<(int x, int y), Tile> Tiles { get; private set; } = new();

        /// <summary>
        /// Adjacency list representing the connections between tiles (land and water).
        /// </summary>
        public Dictionary<(int x, int y), List<(int x, int y)>> GraphEdges { get; private set; } =
            new();

        /// <summary>
        /// Counts the number of STARTFIELD tiles in a board configuration.
        /// </summary>
        /// <param name="config">The board configuration to analyze.</param>
        /// <returns>The number of start fields found.</returns>
        public static int GetMaxPlayers(BoardConfig? config)
        {
            return config?.Tiles?.Count(t => t.Type == TileType.STARTFIELD) ?? 0;
        }

        /// <summary>
        /// Loads the board configuration from a JSON file.
        /// </summary>
        /// <param name="configPath">Path to the board configuration file.</param>
        public void LoadBoardConfig(string configPath)
        {
            string jsonString = File.ReadAllText(configPath);
            LoadBoardConfigFromJson(jsonString);
        }

        /// <summary>
        /// Deserializes and validates a board configuration from a JSON string.
        /// Clears existing data before processing.
        /// </summary>
        /// <param name="configString">The JSON string containing board data.</param>
        /// <exception cref="InvalidDataException">Thrown if validation fails (duplicates, isolation, etc.).</exception>
        public void LoadBoardConfigFromJson(string configString)
        {
            Tiles.Clear();
            GraphEdges.Clear();

            var config = JsonSerializer.Deserialize<BoardConfig>(configString);
            if (config == null || config.Tiles.Count <= 0)
            {
                throw new InvalidDataException("The board config is empty or invalid");
            }

            foreach (var tile in config!.Tiles)
            {
                ValidateAndAddTile(tile);
            }

            ValidateStartFieldExists();

            BuildGraphEdges(config);
            ValidateReachability();
        }

        /// <summary>
        /// Checks for duplicate coordinates and adds the tile to the internal collection.
        /// </summary>
        /// <exception cref="InvalidDataException">Thrown if two tiles have the same coordinate.</exception>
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

        /// <summary>
        /// Ensures the board has at least one starting field for the players.
        /// </summary>
        /// <exception cref="InvalidDataException">Thrown if the config contains no tile with type 'STARTFIELD'.</exception>
        private void ValidateStartFieldExists()
        {
            if (!Tiles.Values.Any(t => t.Type == TileType.STARTFIELD))
            {
                throw new InvalidDataException(
                    "Board validation failed: The board must contain at least one STARTFIELD."
                );
            }
        }

        /// <summary>
        /// Establishes graph edges based on 4-way land adjacency and specified water routes.
        /// </summary>
        /// <exception cref="InvalidDataException">Thrown if the config contains invalid water routes.</exception>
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

        /// <summary>
        /// Uses a Breadth-First Search (BFS) to ensure all tiles are reachable from the first tile.
        /// </summary>
        /// <exception cref="InvalidDataException">Thrown if the graph is disconnected.</exception>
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
