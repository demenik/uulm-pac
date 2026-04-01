using System.Text.Json;
using PomomonServer.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Represents a fully parsed and validated board configuration,
    /// including its tile mapping and navigability graph.
    /// </summary>
    public class ParsedBoardConfig
    {
        /// <summary> Gets or sets the raw board configuration data. </summary>
        public BoardConfig Config { get; set; } = null!;

        /// <summary> Dictionary of all tiles indexed by their (x, y) coordinates. </summary>
        public Dictionary<(int x, int y), Tile> Tiles { get; set; } = new();

        /// <summary> Adjacency list representing the connections between tiles (land and water). </summary>
        public Dictionary<(int x, int y), List<(int x, int y)>> GraphEdges { get; set; } = new();
    }

    /// <summary>
    /// Service for loading, parsing, and validating board configurations.
    /// It also builds a graph representation of the map for reachability checks.
    /// </summary>
    public class BoardConfigService
    {
        /// <summary> Lazy-loaded singleton instance. </summary>
        private static readonly Lazy<BoardConfigService> _instance = new(() =>
            new BoardConfigService()
        );

        /// <summary> Gets the singleton instance of the BoardConfigService. </summary>
        public static BoardConfigService Instance => _instance.Value;

        /// <summary> Internal list holding all loaded and validated board configurations. </summary>
        private readonly List<ParsedBoardConfig> _loadedBoards = new();

        /// <summary> Random number generator for selecting a random configuration. </summary>
        private readonly Random _random = new();

        /// <summary> Private constructor to enforce the Singleton pattern. </summary>
        private BoardConfigService() { }

        /// <summary>
        /// Selects a random parsed board configuration from the pool of loaded boards.
        /// </summary>
        /// <returns>A randomly selected ParsedBoard, or null if the pool is empty.</returns>
        public ParsedBoardConfig? GetRandomConfig()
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
        public IReadOnlyList<ParsedBoardConfig> GetAllConfigs() => _loadedBoards.AsReadOnly();

        /// <summary> Clears all loaded board configurations from the internal pool. </summary>
        public void ClearConfigs() => _loadedBoards.Clear();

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

            var parsedBoard = new ParsedBoardConfig { Config = config };

            foreach (var tile in config.Tiles)
            {
                ValidateAndAddTile(parsedBoard, tile);
            }

            ValidateStartFieldExists(parsedBoard);
            BuildGraphEdges(parsedBoard);
            ValidateReachability(parsedBoard);

            _loadedBoards.Add(parsedBoard);
        }

        /// <summary>
        /// Checks for duplicate coordinates and adds the tile to the board's internal collection.
        /// </summary>
        /// <param name="board">The board object currently being parsed.</param>
        /// <param name="tile">The tile to add.</param>
        /// <exception cref="InvalidDataException">Thrown if two tiles have the same coordinate.</exception>
        private void ValidateAndAddTile(ParsedBoardConfig board, Tile tile)
        {
            var coord = (tile.X, tile.Y);
            if (board.Tiles.ContainsKey(coord))
            {
                throw new InvalidDataException(
                    $"Board validation failed: Duplicate tile found at coordinate {coord}."
                );
            }

            board.Tiles[coord] = tile;
            board.GraphEdges[coord] = new List<(int x, int y)>();
        }

        /// <summary>
        /// Ensures the board has at least one starting field for the players.
        /// </summary>
        /// <param name="board">The board object currently being parsed.</param>
        /// <exception cref="InvalidDataException">Thrown if the config contains no tile with type 'STARTFIELD'.</exception>
        private void ValidateStartFieldExists(ParsedBoardConfig board)
        {
            if (!board.Tiles.Values.Any(t => t.Type == TileType.STARTFIELD))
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
        private void BuildGraphEdges(ParsedBoardConfig board)
        {
            var directions = new (int dx, int dy)[] { (0, 1), (1, 0), (0, -1), (-1, 0) };

            foreach (var coord in board.Tiles.Keys)
            {
                foreach (var dir in directions)
                {
                    var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                    if (board.Tiles.ContainsKey(neighbor))
                    {
                        board.GraphEdges[coord].Add(neighbor);
                    }
                }
            }

            foreach (var route in board.Config.WaterRoutes)
            {
                if (route.Count < 2)
                {
                    throw new InvalidDataException(
                        "Board validation failed: A water route must contain at least 2 coordinates."
                    );
                }

                var startCord = (route[0].X, route[0].Y);
                var endCord = (route[^1].X, route[^1].Y);

                if (board.Tiles.ContainsKey(startCord) && board.Tiles.ContainsKey(endCord))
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
        private void ValidateReachability(ParsedBoardConfig board)
        {
            if (board.Tiles.Count == 0)
                return;

            var startNode = board.Tiles.Keys.First();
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

            if (visited.Count != board.Tiles.Count)
            {
                throw new InvalidDataException(
                    $"Board validation failed: The board contains isolated tiles! Reachable: {visited.Count}, total: {board.Tiles.Count}."
                );
            }
        }
    }
}
