using PomomonServer.Ingame.States;
using PomomonServer.Models;

namespace PomomonServer.Ingame.Phases
{
    /// <summary>
    /// Evaluates combat between two player teams based on the game's battle formulas.
    /// </summary>
    public static class CombatEvaluator
    {
        /// <summary>
        /// Calculates the type advantage modifier (M_{X,t}) for a specific Pom type against the defender's distribution.
        /// Formula (2): M_{X,t} = \sum_{j \in {F,W,P}} m_{t \rightarrow j} * q_{Y,j}
        /// </summary>
        /// <param name="attackerType">The elemental type of the attacking Pom.</param>
        /// <param name="defenderDistribution">The percentage distribution of Pom types in the defending team.</param>
        /// <param name="efficiency">The effectiveness modifiers from the match configuration.</param>
        /// <returns>The calculated type advantage modifier.</returns>
        public static float CalculateTypeAdvantageModifier(
            PomType attackerType,
            Dictionary<PomType, float> defenderDistribution,
            EfficiencyModifiers efficiency
        )
        {
            float modifier = 0f;

            foreach (var (defenderType, proportion) in defenderDistribution)
            {
                float effectivenessFactor = attackerType.GetEffectivenessAgainst(
                    defenderType
                ) switch
                {
                    EffectivenessType.ADVANTAGE => efficiency.Advantage,
                    EffectivenessType.DISADVANTAGE => efficiency.Disadvantage,
                    _ => 1.0f, // Neutral is constant 1.0f
                };

                modifier += effectivenessFactor * proportion;
            }

            return modifier;
        }

        /// <summary>
        /// Calculates the type distribution for a player's team in a territory.
        /// Formula (1): q_{X,t} = Poms_{X,t} / \sum Poms_{X,j}
        /// </summary>
        /// <param name="team">The player team state.</param>
        /// <returns>A dictionary mapping each Pom type to its proportion in the team.</returns>
        public static Dictionary<PomType, float> CalculateTypeDistribution(PlayerTeamState team)
        {
            int total = team.TotalCount;
            var distribution = new Dictionary<PomType, float>();

            if (total == 0)
            {
                return distribution;
            }

            foreach (PomType type in Enum.GetValues<PomType>())
            {
                distribution[type] = (float)team.GetCountByType(type) / total;
            }

            return distribution;
        }

        /// <summary>
        /// Calculates the raw attack power of a team including type advantages.
        /// Formula (4): P_X^{roh} = \sum_{j \in {F,W,P}} KS'_{X,j} * M_{X,j}
        /// </summary>
        /// <param name="team">The attacking player's team state.</param>
        /// <param name="defenderDistribution">The type distribution of the defending team.</param>
        /// <param name="matchConfig">The match configuration for stats and efficiency.</param>
        /// <param name="terrainModifiers">The terrain modifiers for each type in this territory (defaults to 1.0f if not yet implemented).</param>
        /// <returns>The raw attack power.</returns>
        public static float CalculateRawAttackPower(
            PlayerTeamState team,
            Dictionary<PomType, float> defenderDistribution,
            MatchConfig matchConfig,
            Dictionary<PomType, float>? terrainModifiers = null
        )
        {
            float rawAttackPower = 0f;

            foreach (PomType type in Enum.GetValues<PomType>())
            {
                int count = team.GetCountByType(type);
                if (count == 0)
                    continue;

                float baseStrength = matchConfig.Poms[type].Strength;
                float terrainMod = terrainModifiers?.GetValueOrDefault(type, 1.0f) ?? 1.0f;

                // KS'_{X,j} = KS_{X,j} * T_j
                float modifiedCombatStrength = count * baseStrength * terrainMod;

                // M_{X,j}
                float typeAdvantage = CalculateTypeAdvantageModifier(
                    type,
                    defenderDistribution,
                    matchConfig.Battles.CalculationConstants.Efficiency
                );

                rawAttackPower += modifiedCombatStrength * typeAdvantage;
            }

            return rawAttackPower;
        }
    }
}
