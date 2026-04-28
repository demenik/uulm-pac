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

            var (epvWinner, epvLoser) = CalculateLosses(winnerPower, loserPower, reductionFactor, matchConfig);

            return new CombatOutcome
            {
                AttackerPower = attackerRawPower,
                DefenderPower = defenderPower,
                IsAttackerWinner = isAttackerWinner,
                DominanceRatio = dr,
                ReductionFactor = reductionFactor,
                EPVWinner = epvWinner,
                EPVLoser = epvLoser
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
        /// epvWinner = (P_loser * p^red) * K * F_winner
        /// epvLoser = P_winner * K * F_loser
        /// </summary>
        /// <param name="pWinner">Power of the winning player's team</param>
        /// <param name="pLoser">Power of the losing player's team</param>
        /// <param name="pRed">Overhand reduction factor</param>
        /// <param name="matchConfig">The match configuration for factors and intensity.</param>
        /// <returns>A tuple containing (epvWinner, epvLoser).</returns>
        public static (float epvWinner, float epvLoser) CalculateLosses(
            float pWinner,
            float pLoser,
            float pRed,
            MatchConfig matchConfig
        )
        {
            var constants = matchConfig.Battles.CalculationConstants;
            float K = constants.BattleIntensity;
            float epvWinner = (pLoser * pRed) * K * constants.WinnerFactor;
            float epvLoser = pWinner * K * constants.LoserFactor;
            return (epvWinner, epvLoser);
        }


        /// <summary>
        /// Deletes Poms from a team based on the epvLoss.
        /// </summary>
        /// <param name="team">A PlayerTeam</param>
        /// <param name="epvLoss">The calculated EPVLoss of the team</param>
        /// <param name="matchConfig">MatchConfig</param>
        /// <param name="random">Random</param>
        /// <returns>A list of deleted pom guids</returns>
        public static List<Guid> DistributeLosses(PlayerTeamState team, float epvLoss, MatchConfig matchConfig)
        {
            var random = Random.Shared;
            List<Guid> ausgabe = [];

            var randomTypes = Enum.GetValues<PomType>().ToList();
            for (int i = randomTypes.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (randomTypes[i], randomTypes[j]) = (randomTypes[j], randomTypes[i]);
            }

            while (epvLoss > 0 && team.TotalCount > 0)
            {
                bool deletedAtLeastOne = false;
                foreach (var type in randomTypes)
                {
                    var pomToRemove = team.Poms.Values.FirstOrDefault(pom => pom.Type == type);

                    if (pomToRemove != null)
                    {
                        if (team.RemovePom(pomToRemove.PomId))
                        {
                            ausgabe.Add(pomToRemove.PomId);

                            float pomEP = matchConfig.Poms[type].Energy;
                            epvLoss = (epvLoss < pomEP) ? 0 : epvLoss - pomEP;
                            deletedAtLeastOne = true;
                        }
                    }

                    if (epvLoss <= 0) break;
                }

                if (!deletedAtLeastOne) break; // Shouldn't be possible to not delete any if we have epvLoss > 0 and team.TotalCount > 0, but safety first
            }

            return ausgabe;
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

        /// <summary>
        /// Energy point losses for the winner.
        /// </summary>
        public float EPVWinner { get; init; }

        /// <summary>
        /// Energy point losses for the loser.
        /// </summary>
        public float EPVLoser { get; init; }
    }
}
