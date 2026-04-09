using PomomonServer.Models;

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
            if (config.Match.PomFleeChance < 0f || config.Match.PomFleeChance > 1f)
                throw new InvalidDataException("PomFleeChance must be between 0 and 1.");

            foreach (var kvp in config.Match.PomsToCaptureTile)
                if (kvp.Value <= 0)
                    throw new InvalidDataException($"PomsToCaptureTile for {kvp.Key} must be > 0.");

            foreach (var kvp in config.Match.MaxPoms)
                if (kvp.Value <= 0)
                    throw new InvalidDataException($"MaxPoms for {kvp.Key} must be > 0.");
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
            foreach (var pom in config.Poms)
            {
                if (pom.Value.Cost <= 0)
                    throw new InvalidDataException($"Cost for {pom.Key} must be > 0.");
                if (pom.Value.Hunger <= 0)
                    throw new InvalidDataException($"Hunger for {pom.Key} must be > 0.");
                if (pom.Value.Energy <= 0)
                    throw new InvalidDataException($"Energy for {pom.Key} must be > 0.");
                if (pom.Value.Strength <= 0)
                    throw new InvalidDataException($"Strength for {pom.Key} must be > 0.");
            }
        }

        private static void ValidateEconomy(MatchConfig config)
        {
            if (config.Economy.Cost.WaterRoutes <= 0)
                throw new InvalidDataException("WaterRoutes cost must be > 0.");
        }

        private static void ValidateBattlesConstants(MatchConfig config)
        {
            if (
                config.Battles.CalculationConstants.Efficiency.Advantage <= 0
                || config.Battles.CalculationConstants.Efficiency.Disadvantage <= 0
            )
                throw new InvalidDataException("Efficiency constants must be > 0.");
            if (
                config.Battles.CalculationConstants.Terrain.Unique <= 0
                || config.Battles.CalculationConstants.Terrain.Shared <= 0
            )
                throw new InvalidDataException("Terrain constants must be > 0.");
        }
    }
}
