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
        /// <summary> Internal list holding all loaded and validated board configurations. </summary>
        private readonly List<BoardConfig> _loadedBoards = new();

        /// <summary> Random number generator for selecting a random configuration. </summary>
        private readonly Random _random = new();

        /// <summary>
        /// Selects a random parsed board configuration from the pool of loaded boards.
        /// </summary>
        /// <returns>A randomly selected ParsedBoard, or null if the pool is empty.</returns>
        public BoardConfig? GetRandomConfig()
        {
            if (_loadedBoards.Count == 0)
                return null;

            int index = _random.Next(_loadedBoards.Count);
            return _loadedBoards[index];
        }

        /// <summary>
        /// Gets all currently loaded board configurations.
        /// </summary>
        /// <returns>A read-only collection of loaded boards.</returns>
        public IReadOnlyList<BoardConfig> GetAllConfigs() => _loadedBoards.AsReadOnly();

        /// <summary> Clears all loaded board configurations from the internal pool. </summary>
        public void ClearConfigs() => _loadedBoards.Clear();

        /// <summary>
        /// Reads all JSON files inside a directory and tries to load them as board configs.
        /// </summary>
        public void LoadFromDirectory(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
                throw new DirectoryNotFoundException(
                    $"Config directory not found: {directoryPath}"
                );

            var jsonFiles = Directory.GetFiles(directoryPath, "*.json");
            if (jsonFiles.Length == 0)
                throw new FileNotFoundException(
                    $"No JSON files found in directory: {directoryPath}"
                );

            foreach (var filePath in jsonFiles)
            {
                try
                {
                    LoadBoardConfig(filePath);
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException(
                        $"Board config at {filePath} is invalid: {ex.Message}"
                    );
                }
            }

            if (_loadedBoards.Count == 0)
            {
                throw new InvalidOperationException(
                    "Failed to load ANY valid board configuration. Server cannot start."
                );
            }
        }

        /// <summary>
        /// Loads a board configuration from a JSON file and adds it to the pool.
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
            var config = JsonSerializer.Deserialize<BoardConfig>(configString);
            if (config == null || config.Tiles.Count <= 0)
            {
                throw new InvalidDataException("The board config is empty or invalid");
            }

            foreach (var tile in config.Tiles)
            {
                ValidateAndAddTile(config, tile);
            }

            ValidateStartFieldExists(config);
            BuildGraphEdges(config);
            ValidateReachability(config);

            _loadedBoards.Add(config);
        }

        /// <summary>
        /// Checks for duplicate coordinates and adds the tile to the board's internal collection.
        /// </summary>
        /// <param name="board">The board object currently being parsed.</param>
        /// <param name="tile">The tile to add.</param>
        /// <exception cref="InvalidDataException">Thrown if two tiles have the same coordinate.</exception>
        private void ValidateAndAddTile(BoardConfig board, Tile tile)
        {
            var coord = (tile.X, tile.Y);
            if (board.TileMap.ContainsKey(coord))
            {
                throw new InvalidDataException(
                    $"Board validation failed: Duplicate tile found at coordinate {coord}."
                );
            }

            board.TileMap[coord] = tile;
            board.GraphEdges[coord] = new List<(int x, int y)>();
        }

        /// <summary>
        /// Ensures the board has at least one starting field for the players.
        /// </summary>
        /// <param name="board">The board object currently being parsed.</param>
        /// <exception cref="InvalidDataException">Thrown if the config contains no tile with type 'STARTFIELD'.</exception>
        private void ValidateStartFieldExists(BoardConfig board)
        {
            if (!board.TileMap.Values.Any(t => t.Type == TileType.STARTFIELD))
            {
                throw new InvalidDataException(
                    "Board validation failed: The board must contain at least one STARTFIELD."
                );
            }
        }

        /// <summary>
        /// Establishes graph edges based on 4-way land adjacency and specified water routes.
        /// </summary>
        /// <param name="board">The board object currently being parsed.</param>
        /// <exception cref="InvalidDataException">Thrown if the config contains invalid water routes.</exception>
        private void BuildGraphEdges(BoardConfig board)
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
                {
                    throw new InvalidDataException(
                        "Board validation failed: A water route must contain at least 2 coordinates."
                    );
                }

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
                        $"Board validation failed: The board contains an invalid water route. Start node: {startCord}, end node: {endCord}"
                    );
                }
            }
        }

        /// <summary>
        /// Uses a Breadth-First Search (BFS) to ensure all tiles are reachable from the first tile.
        /// </summary>
        /// <param name="board">The board object currently being parsed.</param>
        /// <exception cref="InvalidDataException">Thrown if the graph is disconnected.</exception>
        private void ValidateReachability(BoardConfig board)
        {
            if (board.TileMap.Count == 0)
                return;

            var startNode = board.TileMap.Keys.First();
            var visited = new HashSet<(int x, int y)>();
            var queue = new Queue<(int x, int y)>();

            queue.Enqueue(startNode);
            visited.Add(startNode);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                foreach (var neighbor in board.GraphEdges[current])
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (visited.Count != board.TileMap.Count)
            {
                throw new InvalidDataException(
                    $"Board validation failed: The board contains isolated tiles! Reachable: {visited.Count}, total: {board.TileMap.Count}."
                );
            }
        }
    }
}
