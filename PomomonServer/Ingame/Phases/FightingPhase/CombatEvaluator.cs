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
        /// Calculates the modified combat strength (KS'_{X,t}) for a specific Pom type.
        /// Formula (3): KS'_{X,t} = KS_{X,t} * T_t
        /// </summary>
        /// <param name="team">The player team state.</param>
        /// <param name="type">The Pom type.</param>
        /// <param name="terrain">The terrain of the territory.</param>
        /// <param name="matchConfig">The match configuration.</param>
        /// <returns>The modified combat strength.</returns>
        public static float CalculateModifiedCombatStrength(
            PlayerTeamState team,
            PomType type,
            TerrainType terrain,
            MatchConfig matchConfig
        )
        {
            int count = team.GetCountByType(type);
            if (count == 0)
                return 0f;

            float baseStrength = matchConfig.Poms[type].Strength;
            float terrainMod = matchConfig.GetTerrainModifier(terrain, type);

            return count * baseStrength * terrainMod;
        }

        /// <summary>
        /// Calculates the raw attack power of a team including type advantages and terrain modifiers.
        /// Formula (4): P_X^{roh} = \sum_{j \in {F,W,P}} KS'_{X,j} * M_{X,j}
        /// </summary>
        /// <param name="team">The attacking player's team state.</param>
        /// <param name="defenderDistribution">The type distribution of the defending team.</param>
        /// <param name="terrain">The terrain of the territory.</param>
        /// <param name="matchConfig">The match configuration for stats and efficiency.</param>
        /// <returns>The raw attack power.</returns>
        public static float CalculateRawAttackPower(
            PlayerTeamState team,
            Dictionary<PomType, float> defenderDistribution,
            TerrainType terrain,
            MatchConfig matchConfig
        )
        {
            float rawAttackPower = 0f;

            foreach (PomType type in Enum.GetValues<PomType>())
            {
                // KS'_{X,j}
                float modifiedCombatStrength = CalculateModifiedCombatStrength(
                    team,
                    type,
                    terrain,
                    matchConfig
                );

                if (modifiedCombatStrength == 0)
                    continue;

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

        /// <summary>
        /// Evaluates the outcome of a combat between an attacker and a defender.
        /// Applies the defender bonus and determines the winner based on the power comparison.
        /// </summary>
        /// <param name="attackerRawPower">The raw attack power of the attacking team.</param>
        /// <param name="defenderRawPower">The raw attack power of the defending team.</param>
        /// <param name="matchConfig">The match configuration containing the defender bonus.</param>
        /// <returns>A <see cref="CombatOutcome"/> representing the results of the combat.</returns>
        public static CombatOutcome EvaluateCombatOutcome(
            float attackerRawPower,
            float defenderRawPower,
            MatchConfig matchConfig
        )
        {
            float defenderBonus = matchConfig.Battles.CalculationConstants.DefenderBonus;
            float defenderPower = defenderRawPower * defenderBonus;

            // Winner is Attacker if P_A > P_D, else Winner is Defender (tie goes to defender)
            bool isAttackerWinner = attackerRawPower > defenderPower;

            float winnerPower = isAttackerWinner ? attackerRawPower : defenderPower;
            float loserPower = isAttackerWinner ? defenderPower : attackerRawPower;

            // dr = P_winner / P_loser
            // If loserPower is 0, we treat it as highly dominant (handled by the reduction formula safely)
            float dr = loserPower > 0 ? winnerPower / loserPower : float.PositiveInfinity;
            float reductionFactor = CalculateReductionFactor(dr, matchConfig.Battles.CalculationConstants.DominanceFactor);

            return new CombatOutcome
            {
                AttackerPower = attackerRawPower,
                DefenderPower = defenderPower,
                IsAttackerWinner = isAttackerWinner,
                DominanceRatio = dr,
                ReductionFactor = reductionFactor
            };
        }

        /// <summary>
        /// Calculates the reduction factor p_red.
        /// Formula: p_red = 1 / (1 + df * (dr - 1))
        /// </summary>
        /// <param name="dr">The dominance ratio (P_winner / P_loser).</param>
        /// <param name="df">The dominance factor from match configuration.</param>
        /// <returns>The reduction factor (0 to 1).</returns>
        public static float CalculateReductionFactor(float dr, float df)
        {
            if (float.IsInfinity(dr))
                return 0f;
            if (dr <= 1.0f)
                return 1.0f; // No reduction if not superior, shouldn't even be possible at this point, but safety first

            return 1.0f / (1.0f + df * (dr - 1.0f));
        }

        /// <summary>
        /// Calculates the amount of Poms lost for both winner and loser.
        /// Losses_winner = p_red * Intensity * WinnerFactor * Poms_winner
        /// Losses_loser = Intensity * LoserFactor * Poms_loser
        /// </summary>
        /// <param name="winnerCount">The total number of Poms in the winner's team.</param>
        /// <param name="loserCount">The total number of Poms in the loser's team.</param>
        /// <param name="outcome">The outcome of the combat evaluation including the reduction factor.</param>
        /// <param name="matchConfig">The match configuration for factors and intensity.</param>
        /// <returns>A tuple containing (WinnerLosses, LoserLosses).</returns>
        public static (int EPV_winner, int EPV_loser) CalculateLosses(
            int winnerCount,
            int loserCount,
            CombatOutcome outcome,
            MatchConfig matchConfig
        )
        {
            var constants = matchConfig.Battles.CalculationConstants;
            float intensity = constants.BattleIntensity;

            // Winner losses: Reduced by p_red
            float winnerLossesRaw =
                outcome.ReductionFactor * intensity * constants.WinnerFactor * winnerCount;
            int winnerLosses = (int)Math.Round(winnerLossesRaw);

            // Loser losses: Standard factor
            float loserLossesRaw = intensity * constants.LoserFactor * loserCount;
            int loserLosses = (int)Math.Round(loserLossesRaw);

            // Ensure we don't lose more Poms than we have
            return (Math.Min(winnerCount, winnerLosses), Math.Min(loserCount, loserLosses));
        }
    }

    /// <summary>
    /// Represents the outcome of a combat evaluation.
    /// </summary>
    public record CombatOutcome
    {
        /// <summary>
        /// The final attack power of the attacker.
        /// </summary>
        public float AttackerPower { get; init; }

        /// <summary>
        /// The final attack power of the defender (including bonus).
        /// </summary>
        public float DefenderPower { get; init; }

        /// <summary>
        /// Whether the attacker won the combat.
        /// </summary>
        public bool IsAttackerWinner { get; init; }

        /// <summary>
        /// The calculated dominance ratio between winner and loser.
        /// </summary>
        public float DominanceRatio { get; init; }

        /// <summary>
        /// The loss reduction factor for the winner.
        /// </summary>
        public float ReductionFactor { get; init; }
    }
}
