using System.Text.Json;
using PomomonServer.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Service responsible for loading, parsing, and validating the match configuration.
    /// </summary>
    public class MatchConfigService
    {
        /// <summary> Internal list holding all loaded and validated match configurations. </summary>
        private readonly List<MatchConfig> _loadedConfigs = new();

        /// <summary> Random number generator for selecting a random configuration. </summary>
        private readonly Random _random = new();

        /// <summary>
        /// Selects a random match configuration from the pool of loaded configurations.
        /// </summary>
        /// <returns>A randomly selected MatchConfig, or null if the pool is empty.</returns>
        public MatchConfig? GetRandomConfig()
        {
            if (_loadedConfigs.Count == 0)
                return null;

            int index = _random.Next(_loadedConfigs.Count);
            return _loadedConfigs[index];
        }

        /// <summary>
        /// Gets all currently loaded match configurations.
        /// </summary>
        /// <returns>A read-only collection of loaded match configs.</returns>
        public IReadOnlyList<MatchConfig> GetAllConfigs() => _loadedConfigs.AsReadOnly();

        /// <summary> Clears all loaded match configurations from the internal pool. </summary>
        public void ClearConfigs() => _loadedConfigs.Clear();

        /// <summary>
        /// Reads all JSON files inside a directory and tries to load them as match configs.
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
                    LoadMatchConfig(filePath);
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException(
                        $"Match config at {filePath} is invalid: {ex.Message}"
                    );
                }
            }

            if (_loadedConfigs.Count == 0)
            {
                throw new InvalidOperationException(
                    "Failed to load ANY valid board configuration. Server cannot start."
                );
            }
        }

        /// <summary>
        /// Loads a match configuration from a specified file path and adds it to the pool.
        /// </summary>
        /// <param name="configPath">The path to the JSON configuration file.</param>
        /// <exception cref="FileNotFoundException">Thrown if the specified file cannot be found.</exception>
        /// <exception cref="InvalidDataException">Thrown if the configuration data is invalid.</exception>
        public void LoadMatchConfig(string configPath)
        {
            string jsonString = File.ReadAllText(configPath);
            LoadMatchConfigFromJson(jsonString);
        }

        /// <summary>
        /// Deserializes, validates, and adds a match configuration from a JSON string to the pool.
        /// </summary>
        /// <param name="jsonString">The JSON string containing the match configuration.</param>
        /// <exception cref="InvalidDataException">Thrown if the JSON is malformed or if any logical validations fail.</exception>
        public void LoadMatchConfigFromJson(string jsonString)
        {
            var config = JsonSerializer.Deserialize<MatchConfig>(jsonString);
            if (config == null)
            {
                throw new InvalidDataException("The match config is empty or invalid");
            }

            ValidateMatchSettings(config);
            ValidateDurations(config);
            ValidatePoms(config);
            ValidateEconomy(config);
            ValidateBattlesConstants(config);

            _loadedConfigs.Add(config);
        }

        /// <summary>
        /// Validates the core match settings, including rounds, flee chances, and Pom limits.
        /// </summary>
        /// <param name="config">The configuration object to validate.</param>
        /// <exception cref="InvalidDataException">Thrown if any match setting value is out of the allowed bounds.</exception>
        private void ValidateMatchSettings(MatchConfig config)
        {
            if (config.Match.MaxRounds <= 0)
                throw new InvalidDataException("MaxRounds needs to be greater than 0.");

            if (config.Match.PomFleeChance < 0f || config.Match.PomFleeChance > 1f)
                throw new InvalidDataException("PomFleeChance must be between 0 and 1.");

            foreach (var kvp in config.Match.PomsToCaptureTile)
            {
                if (kvp.Value <= 0)
                    throw new InvalidDataException(
                        $"PomsToCaptureTile for {kvp.Key} must be greater than 0."
                    );
            }

            foreach (var kvp in config.Match.MaxPoms)
            {
                if (kvp.Value <= 0)
                    throw new InvalidDataException(
                        $"MaxPoms for {kvp.Key} must be greater than 0."
                    );
            }
        }

        /// <summary>
        /// Validates the durations for all game phases and their respective animations.
        /// </summary>
        /// <param name="config">The configuration object to validate.</param>
        /// <exception cref="InvalidDataException">Thrown if durations are not positive or if animation durations exceed phase durations.</exception>
        private void ValidateDurations(MatchConfig config)
        {
            if (config.Durations.Lobby <= 0)
                throw new InvalidDataException("Lobby duration must be greater than 0.");

            ValidatePhaseAndAnimation(
                "supply",
                config.Durations.Supply,
                config.Durations.SupplyAnimation
            );
            ValidatePhaseAndAnimation(
                "place",
                config.Durations.Place,
                config.Durations.PlaceAnimation
            );
            ValidatePhaseAndAnimation(
                "move",
                config.Durations.Move,
                config.Durations.MoveAnimation
            );
            ValidatePhaseAndAnimation(
                "fighting",
                config.Durations.Fighting,
                config.Durations.FightingAnimation
            );
            ValidatePhaseAndAnimation("end", config.Durations.End, config.Durations.EndAnimation);
        }

        /// <summary>
        /// Helper method to validate the relationship between a phase's total duration and its animation duration.
        /// </summary>
        /// <param name="phaseName">The name of the phase being validated.</param>
        /// <param name="duration">The total duration of the phase in milliseconds.</param>
        /// <param name="animationDuration">The duration of the animation in milliseconds.</param>
        /// <exception cref="InvalidDataException">Thrown if durations are invalid or logically incorrect.</exception>
        private void ValidatePhaseAndAnimation(
            string phaseName,
            int duration,
            int animationDuration
        )
        {
            if (duration <= 0)
                throw new InvalidDataException(
                    $"Duration for phase '{phaseName}' must be greater than 0."
                );
            if (animationDuration <= 0)
                throw new InvalidDataException(
                    $"Animation duration for phase '{phaseName}' must be greater than 0."
                );
            if (animationDuration >= duration)
                throw new InvalidDataException(
                    $"Animation duration for phase '{phaseName}' must be smaller than phase duration."
                );
        }

        /// <summary>
        /// Validates the statistical attributes of all configured Poms.
        /// </summary>
        /// <param name="config">The configuration object to validate.</param>
        /// <exception cref="InvalidDataException">Thrown if any Pom statistic is not greater than 0.</exception>
        private void ValidatePoms(MatchConfig config)
        {
            foreach (var pom in config.Poms)
            {
                if (pom.Value.Cost <= 0)
                    throw new InvalidDataException(
                        $"Cost for Pom {pom.Key} must be greater than 0."
                    );
                if (pom.Value.Hunger <= 0)
                    throw new InvalidDataException(
                        $"Hunger for Pom {pom.Key} must be greater than 0."
                    );
                if (pom.Value.Energy <= 0)
                    throw new InvalidDataException(
                        $"Energy for Pom {pom.Key} must be greater than 0."
                    );
                if (pom.Value.Strength <= 0)
                    throw new InvalidDataException(
                        $"Strength for Pom {pom.Key} must be greater than 0."
                    );
            }
        }

        /// <summary>
        /// Validates the economic settings, such as route costs.
        /// </summary>
        /// <param name="config">The configuration object to validate.</param>
        /// <exception cref="InvalidDataException">Thrown if any economic cost is not greater than 0.</exception>
        private void ValidateEconomy(MatchConfig config)
        {
            if (config.Economy.Cost.WaterRoutes <= 0)
                throw new InvalidDataException("WaterRoutes cost must be greater than 0.");
        }

        /// <summary>
        /// Validates the constants used for battle calculations, such as efficiency and terrain modifiers.
        /// </summary>
        /// <param name="config">The configuration object to validate.</param>
        /// <exception cref="InvalidDataException">Thrown if modifiers are not strictly positive.</exception>
        private void ValidateBattlesConstants(MatchConfig config)
        {
            if (
                config.Battles.CalculationConstants.Efficiency.Advantage <= 0
                || config.Battles.CalculationConstants.Efficiency.Disadvantage <= 0
            )
                throw new InvalidDataException("Efficiency constants must be greater than 0.");
            if (
                config.Battles.CalculationConstants.Terrain.Unique <= 0
                || config.Battles.CalculationConstants.Terrain.Shared <= 0
            )
                throw new InvalidDataException("Terrain constants must be greater than 0.");
        }
    }
}
