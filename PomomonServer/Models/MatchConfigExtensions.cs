namespace PomomonServer.Models
{
    /// <summary>
    /// Extension methods for <see cref="MatchConfig"/> to handle game logic calculations.
    /// </summary>
    public static class MatchConfigExtensions
    {
        /// <summary>
        /// Determines the terrain modifier for a specific Pom type on a specific terrain based on the match configuration.
        /// </summary>
        /// <param name="config">The match configuration containing the modifier values.</param>
        /// <param name="terrain">The terrain type of the territory.</param>
        /// <param name="pomType">The elemental type of the Pom.</param>
        /// <returns>The calculated multiplier (e.g., 1.25f, 1.1f, or 1.0f).</returns>
        public static float GetTerrainModifier(
            this MatchConfig config,
            TerrainType terrain,
            PomType pomType
        )
        {
            var modifiers = config.Battles.CalculationConstants.Terrain;

            return terrain switch
            {
                TerrainType.SAVANNA => pomType switch
                {
                    PomType.FIRE => modifiers.Unique,
                    _ => 1.0f,
                },
                TerrainType.GLACIER => pomType switch
                {
                    PomType.WATER => modifiers.Unique,
                    _ => 1.0f,
                },
                TerrainType.FOREST => pomType switch
                {
                    PomType.PLANT => modifiers.Unique,
                    _ => 1.0f,
                },
                TerrainType.CANYON => pomType switch
                {
                    PomType.FIRE => modifiers.Shared,
                    PomType.WATER => modifiers.Shared,
                    _ => 1.0f,
                },
                TerrainType.VOLCANICSOIL => pomType switch
                {
                    PomType.FIRE => modifiers.Shared,
                    PomType.PLANT => modifiers.Shared,
                    _ => 1.0f,
                },
                TerrainType.SWAMP => pomType switch
                {
                    PomType.WATER => modifiers.Shared,
                    PomType.PLANT => modifiers.Shared,
                    _ => 1.0f,
                },
                _ => 1.0f,
            };
        }
        /// <summary>
        /// Gets the total action duration for a specific phase type from the configuration.
        /// </summary>
        public static int GetPhaseDuration(this MatchConfig config, PhaseType type)
        {
            return type switch
            {
                PhaseType.SUPPLY_PHASE => config.Durations.Supply,
                PhaseType.PLACEMENT_PHASE => config.Durations.Place,
                PhaseType.MOVEMENT_PHASE => config.Durations.Move,
                PhaseType.FIGHT_PHASE => config.Durations.Fighting,
                PhaseType.END_PHASE => config.Durations.End,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
            };
        }

        /// <summary>
        /// Gets the animation duration for a specific phase type from the configuration.
        /// </summary>
        public static int GetAnimationDuration(this MatchConfig config, PhaseType type)
        {
            return type switch
            {
                PhaseType.SUPPLY_PHASE => config.Durations.SupplyAnimation,
                PhaseType.PLACEMENT_PHASE => config.Durations.PlaceAnimation,
                PhaseType.MOVEMENT_PHASE => config.Durations.MoveAnimation,
                PhaseType.FIGHT_PHASE => config.Durations.FightingAnimation,
                PhaseType.END_PHASE => config.Durations.EndAnimation,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
            };
        }
    }
}
