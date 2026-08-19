using PomomonShared.Models;

namespace PomomonServer.Services
{
    /// <summary>
    /// Helper class to parse and validate match configurations.
    /// </summary>
    public static class MatchConfigValidator
    {
        /// <summary>
        /// Deserializes the JSON string and fully validates the match settings.
        /// </summary>
        public static MatchConfig ParseAndValidate(string jsonString)
        {
            var config = jsonString.FromJson<MatchConfig>();
            if (config == null)
                throw new InvalidDataException("The match config is empty or invalid.");

            ValidateMatchSettings(config);
            ValidateDurations(config);
            ValidatePoms(config);
            ValidateEconomy(config);
            ValidateBattlesConstants(config);

            return config;
        }

        private static void ValidateMatchSettings(MatchConfig config)
        {
            if (config.Match.MaxRounds <= 0)
                throw new InvalidDataException("MaxRounds needs to be greater than 0.");
            if (config.Match.MaxStrikes < 0)
                throw new InvalidDataException("MaxStrikes must be >= 0.");
            if (config.Match.PomFleeChance < 0f || config.Match.PomFleeChance > 1f)
                throw new InvalidDataException("PomFleeChance must be between 0 and 1.");
            if (config.BlastOffRound < 0)
                throw new InvalidDataException("BlastOffRound must be atleast 0.");
            if (config.KidnappingFactor < 0f || config.KidnappingFactor > 1f)
                throw new InvalidDataException("KidnappingFactor must be between 0 and 1.");

            var requiredTileTypes = new[] { TileType.NORMAL, TileType.BERRYFARM, TileType.ARENA };
            foreach (var type in requiredTileTypes)
            {
                if (!config.Match.PomsToCaptureTile.ContainsKey(type))
                    throw new InvalidDataException(
                        $"PomsToCaptureTile is missing configuration for {type}."
                    );
                if (config.Match.PomsToCaptureTile[type] <= 0)
                    throw new InvalidDataException($"PomsToCaptureTile for {type} must be > 0.");

                if (!config.Match.MaxPoms.ContainsKey(type))
                    throw new InvalidDataException($"MaxPoms is missing configuration for {type}.");
                if (config.Match.MaxPoms[type] <= 0)
                    throw new InvalidDataException($"MaxPoms for {type} must be > 0.");
            }
        }

        private static void ValidateDurations(MatchConfig config)
        {
            if (config.Durations.Lobby <= 0)
                throw new InvalidDataException("Lobby duration must be > 0.");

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

        private static void ValidatePhaseAndAnimation(
            string phaseName,
            int duration,
            int animationDuration
        )
        {
            if (duration <= 0)
                throw new InvalidDataException($"Duration for '{phaseName}' must be > 0.");
            if (animationDuration <= 0)
                throw new InvalidDataException($"Animation for '{phaseName}' must be > 0.");
            if (animationDuration >= duration)
                throw new InvalidDataException(
                    $"Animation for '{phaseName}' must be smaller than phase duration."
                );
        }

        private static void ValidatePoms(MatchConfig config)
        {
            var requiredPomTypes = Enum.GetValues<PomType>();
            foreach (var type in requiredPomTypes)
            {
                if (!config.Poms.ContainsKey(type))
                    throw new InvalidDataException(
                        $"Match config is missing stats for Pom type: {type}"
                    );

                var stats = config.Poms[type];
                if (stats.Cost <= 0)
                    throw new InvalidDataException($"Cost for {type} must be > 0.");
                if (stats.Hunger <= 0)
                    throw new InvalidDataException($"Hunger for {type} must be > 0.");
                if (stats.Energy <= 0)
                    throw new InvalidDataException($"Energy for {type} must be > 0.");
                if (stats.Strength <= 0)
                    throw new InvalidDataException($"Strength for {type} must be > 0.");
            }
        }

        private static void ValidateEconomy(MatchConfig config)
        {
            if (config.Economy.Start.Berries < 0)
                throw new InvalidDataException("Starting berries must be >= 0.");

            var requiredPomTypes = Enum.GetValues<PomType>();
            foreach (var type in requiredPomTypes)
            {
                if (!config.Economy.Start.Poms.ContainsKey(type))
                    throw new InvalidDataException($"Starting Poms is missing configuration for {type}.");
                if (config.Economy.Start.Poms[type] < 0)
                    throw new InvalidDataException($"Starting Poms for {type} must be >= 0.");
            }

            if (config.Economy.Income.Tile < 0)
                throw new InvalidDataException("Income per tile must be >= 0.");
            if (config.Economy.Income.FarmBonus < 0)
                throw new InvalidDataException("Income farm bonus must be >= 0.");

            if (config.Economy.Cost.WaterRoutes < 0)
                throw new InvalidDataException("WaterRoutes cost must be >= 0.");
        }

        private static void ValidateBattlesConstants(MatchConfig config)
        {
            var eff = config.Battles.CalculationConstants.Efficiency;
            if (eff.Advantage < 1.0f)
                throw new InvalidDataException("Pom advantage modifier must be >= 1.0.");
            if (eff.Disadvantage > 1.0f)
                throw new InvalidDataException("Pom disadvantage modifier must be <= 1.0.");
            if (eff.Disadvantage < 0f)
                throw new InvalidDataException("Pom disadvantage modifier must be >= 0.");

            var terrain = config.Battles.CalculationConstants.Terrain;
            if (terrain.Unique < terrain.Shared)
                throw new InvalidDataException(
                    "Unique terrain modifier must be >= shared terrain modifier."
                );
            if (terrain.Shared < 1.0f)
                throw new InvalidDataException("Shared terrain modifier must be >= 1.0 (Neutral).");

            if (config.Battles.CalculationConstants.DefenderBonus < 1.0f)
                throw new InvalidDataException("Defender bonus must be >= 1.0.");
        }
    }
}
