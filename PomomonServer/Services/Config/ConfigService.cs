using PomomonServer.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Represents a validated pair of a board and match configuration from a specific lobby folder.
    /// </summary>
    public record ConfigPair(string LobbyName, BoardConfig Board, MatchConfig Match);

    /// <summary>
    /// Service for loading, parsing, and validating board and match configurations
    /// according to the standardized lobby folder structure.
    /// </summary>
    public class ConfigService
    {
        private readonly List<ConfigPair> _loadedConfigPairs = new();
        private readonly Random _random = new();

        /// <summary>
        /// Selects a random validated configuration pair.
        /// </summary>
        /// <returns>A randomly selected ConfigPair, or null if none are loaded.</returns>
        public ConfigPair GetRandomConfigPair()
        {
            if (_loadedConfigPairs.Count == 0)
                throw new InvalidOperationException("Failed to find config pairs.");

            int index = _random.Next(_loadedConfigPairs.Count);
            return _loadedConfigPairs[index];
        }

        /// <summary> Gets all currently loaded configuration pairs. </summary>
        public IReadOnlyList<ConfigPair> GetAllConfigPairs() => _loadedConfigPairs.AsReadOnly();

        /// <summary> Clears all loaded configurations. </summary>
        public void ClearConfigs() => _loadedConfigPairs.Clear();

        /// <summary> Loads configurations from the specified base path. </summary>
        public void LoadConfigs(string basePath)
        {
            if (!Directory.Exists(basePath))
                throw new DirectoryNotFoundException(
                    $"Config base directory not found: {basePath}"
                );

            var directories = Directory.GetDirectories(basePath);
            var lobbyDirs = directories
                .Where(d =>
                    Path.GetFileName(d).StartsWith("lobby", StringComparison.OrdinalIgnoreCase)
                )
                .ToList();

            if (lobbyDirs.Count == 0)
                throw new DirectoryNotFoundException(
                    $"No 'lobbyX' folders found in directory: {basePath}"
                );

            foreach (var lobbyDir in lobbyDirs)
            {
                string lobbyName = Path.GetFileName(lobbyDir);
                string boardPath = Path.Combine(lobbyDir, "board.json");
                string gamePath = Path.Combine(lobbyDir, "game.json");

                if (!File.Exists(boardPath) || !File.Exists(gamePath))
                {
                    Console.WriteLine(
                        $"[Warning] Skipping {lobbyName}: Missing board.json or game.json"
                    );
                    continue;
                }

                try
                {
                    LoadConfigPairFromJson(
                        lobbyName,
                        File.ReadAllText(boardPath),
                        File.ReadAllText(gamePath)
                    );
                    Console.WriteLine($"[Info] Successfully loaded configs for {lobbyName}");
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException(
                        $"Configuration in {lobbyName} is invalid: {ex.Message}"
                    );
                }
            }

            if (_loadedConfigPairs.Count == 0)
            {
                throw new InvalidOperationException(
                    "Failed to load ANY valid configuration pairs. Server cannot start."
                );
            }
        }

        /// <summary>
        /// Manually loads a config pair from JSON strings.
        /// </summary>
        public void LoadConfigPairFromJson(string lobbyName, string boardJson, string matchJson)
        {
            var boardConfig = BoardConfigValidator.ParseAndValidate(boardJson);
            var matchConfig = MatchConfigValidator.ParseAndValidate(matchJson);

            _loadedConfigPairs.Add(new ConfigPair(lobbyName, boardConfig, matchConfig));
        }
    }
}
