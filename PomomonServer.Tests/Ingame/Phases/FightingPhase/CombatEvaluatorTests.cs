using PomomonServer.Ingame.Phases;
using PomomonServer.Ingame.States;
using PomomonServer.Models;

namespace PomomonServer.Tests.Ingame.Phases
{
    public class CombatEvaluatorTests
    {
        private readonly MatchConfig _config = MatchConfig.Default;

        [Theory]
        [InlineData(PomType.FIRE, PomType.PLANT, EffectivenessType.ADVANTAGE)]
        [InlineData(PomType.PLANT, PomType.WATER, EffectivenessType.ADVANTAGE)]
        [InlineData(PomType.WATER, PomType.FIRE, EffectivenessType.ADVANTAGE)]
        [InlineData(PomType.FIRE, PomType.WATER, EffectivenessType.DISADVANTAGE)]
        [InlineData(PomType.WATER, PomType.PLANT, EffectivenessType.DISADVANTAGE)]
        [InlineData(PomType.PLANT, PomType.FIRE, EffectivenessType.DISADVANTAGE)]
        [InlineData(PomType.FIRE, PomType.FIRE, EffectivenessType.NEUTRAL)]
        public void GetEffectivenessAgainst_MatchesMatrix(
            PomType attacker,
            PomType target,
            EffectivenessType expected
        )
        {
            Assert.Equal(expected, attacker.GetEffectivenessAgainst(target));
        }

        [Fact]
        public void CalculateTypeDistribution_CorrectProportions()
        {
            var team = new PlayerTeamState();
            var owner = Guid.NewGuid();
            team.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = owner,
                    Type = PomType.FIRE,
                }
            );
            team.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = owner,
                    Type = PomType.FIRE,
                }
            );
            team.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = owner,
                    Type = PomType.WATER,
                }
            );
            team.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = owner,
                    Type = PomType.PLANT,
                }
            );

            var distribution = CombatEvaluator.CalculateTypeDistribution(team);

            Assert.Equal(0.5f, distribution[PomType.FIRE]);
            Assert.Equal(0.25f, distribution[PomType.WATER]);
            Assert.Equal(0.25f, distribution[PomType.PLANT]);
        }

        [Theory]
        [InlineData(PomType.FIRE, PomType.FIRE, 1.0f)] // Neutral
        [InlineData(PomType.FIRE, PomType.PLANT, 1.5f)] // Advantage (from Default MatchConfig)
        [InlineData(PomType.FIRE, PomType.WATER, 0.5f)] // Disadvantage (from Default MatchConfig)
        public void CalculateTypeAdvantageModifier_ReflectsEfficiency(
            PomType attacker,
            PomType target,
            float expectedModifier
        )
        {
            var defenderDist = new Dictionary<PomType, float>
            {
                { target, 1.0f },
                { (PomType)(((int)target + 1) % 3), 0.0f },
                { (PomType)(((int)target + 2) % 3), 0.0f },
            };

            var modifier = CombatEvaluator.CalculateTypeAdvantageModifier(
                attacker,
                defenderDist,
                _config.Battles.CalculationConstants.Efficiency
            );

            Assert.Equal(expectedModifier, modifier);
        }

        [Fact]
        public void CalculateRawAttackPower_MixedTeam_WithTerrain()
        {
            var owner = Guid.NewGuid();
            var attackerTeam = new PlayerTeamState();
            // 1 Fire Pom (Strength 7)
            attackerTeam.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = owner,
                    Type = PomType.FIRE,
                }
            );

            // Defender has 100% Plant (Fire has advantage)
            var defenderDist = new Dictionary<PomType, float>
            {
                { PomType.FIRE, 0.0f },
                { PomType.WATER, 0.0f },
                { PomType.PLANT, 1.0f },
            };

            // Savanna is unique for Fire (Default 1.25)
            var power = CombatEvaluator.CalculateRawAttackPower(
                attackerTeam,
                defenderDist,
                TerrainType.SAVANNA,
                _config
            );

            // Calculation: 1 * 7 * Advantage (1.5) * Terrain (1.25) = 13.125
            Assert.Equal(13.125f, power);
        }

        [Fact]
        public void CalculateRawAttackPower_CanyonExampleFromLastenheft()
        {
            // Set up config according to the example
            var customConfig = MatchConfig.Default;
            customConfig.Battles.CalculationConstants.Efficiency.Advantage = 1.25f;
            customConfig.Battles.CalculationConstants.Efficiency.Disadvantage = 0.85f;
            customConfig.Battles.CalculationConstants.Terrain.Shared = 1.15f;
            customConfig.Battles.CalculationConstants.Terrain.Unique = 1.3f;

            customConfig.Poms[PomType.FIRE].Strength = 7;
            customConfig.Poms[PomType.WATER].Strength = 5;
            customConfig.Poms[PomType.PLANT].Strength = 6;

            var ownerA = Guid.NewGuid();
            var teamA = new PlayerTeamState();
            // Team A: 6 Fire, 2 Water
            for (int i = 0; i < 6; i++)
                teamA.AddPom(
                    new Pom
                    {
                        PomId = Guid.NewGuid(),
                        OwnerId = ownerA,
                        Type = PomType.FIRE,
                    }
                );
            for (int i = 0; i < 2; i++)
                teamA.AddPom(
                    new Pom
                    {
                        PomId = Guid.NewGuid(),
                        OwnerId = ownerA,
                        Type = PomType.WATER,
                    }
                );

            var ownerB = Guid.NewGuid();
            var teamB = new PlayerTeamState();
            // Team B: 1 Fire, 1 Water, 5 Plant
            teamB.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerB,
                    Type = PomType.FIRE,
                }
            );
            teamB.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerB,
                    Type = PomType.WATER,
                }
            );
            for (int i = 0; i < 5; i++)
                teamB.AddPom(
                    new Pom
                    {
                        PomId = Guid.NewGuid(),
                        OwnerId = ownerB,
                        Type = PomType.PLANT,
                    }
                );

            var distB = CombatEvaluator.CalculateTypeDistribution(teamB);

            var powerA = CombatEvaluator.CalculateRawAttackPower(
                teamA,
                distB,
                TerrainType.CANYON,
                customConfig
            );

            // Value from Lastenheft: ~66.569
            Assert.Equal(66.569f, powerA, 3);
        }

        [Fact]
        public void EvaluateCombatOutcome_AppliesDefenderBonusAndTieBreaker()
        {
            var config = MatchConfig.Default;
            config.Battles.CalculationConstants.DefenderBonus = 1.1f;

            // Case 1: Attacker has more power, but less than defender with bonus
            // P_A = 100, P_D_raw = 95 => P_D = 95 * 1.1 = 104.5
            // P_A < P_D => Defender wins
            var result1 = CombatEvaluator.EvaluateCombatOutcome(100f, 95f, config);
            Assert.False(result1.IsAttackerWinner);

            // Case 2: Attacker has more power than defender with bonus
            // P_A = 110, P_D_raw = 95 => P_D = 95 * 1.1 = 104.5
            // P_A > P_D => Attacker wins
            var result2 = CombatEvaluator.EvaluateCombatOutcome(110f, 95f, config);
            Assert.True(result2.IsAttackerWinner);

            // Case 3: Exact tie after bonus
            // P_A = 110, P_D_raw = 100 => P_D = 100 * 1.1 = 110
            // P_A == P_D => Defender wins
            var result3 = CombatEvaluator.EvaluateCombatOutcome(110f, 100f, config);
            Assert.False(result3.IsAttackerWinner);

            // Case 4: Defender raw power is already higher
            var result4 = CombatEvaluator.EvaluateCombatOutcome(80f, 90f, config);
            Assert.False(result4.IsAttackerWinner);
        }

        [Fact]
        public void EvaluateCombatOutcome_CalculatesDominanceAndReductionCorrectly()
        {
            var config = MatchConfig.Default;
            config.Battles.CalculationConstants.DefenderBonus = 1.0f; // Simplified

            // Case 1: Balanced Forces (P_A = 100, P_D = 100) => dr = 1.0, p_red = 1.0
            var result1 = CombatEvaluator.EvaluateCombatOutcome(100f, 100f, config);
            Assert.Equal(1.0f, result1.DominanceRatio);
            Assert.Equal(1.0f, result1.ReductionFactor);

            // Case 2: Superior Winner (P_A = 200, P_D = 100) => dr = 2.0
            // p_red = 1 / (1 + 1.2 * (2.0 - 1.0)) = 1 / (1 + 1.2) = 1 / 2.2 = 0.4545...
            var result2 = CombatEvaluator.EvaluateCombatOutcome(200f, 100f, config);
            Assert.Equal(2.0f, result2.DominanceRatio);
            Assert.Equal(1.0f / 2.2f, result2.ReductionFactor, 5);

            // Case 3: Extremely Superior (P_D = 0) => dr = Inf, p_red = 0
            var result3 = CombatEvaluator.EvaluateCombatOutcome(100f, 0f, config);
            Assert.True(float.IsInfinity(result3.DominanceRatio));
            Assert.Equal(0.0f, result3.ReductionFactor);
        }

        [Theory]
        [InlineData(1.0f, 1.0f)] // dr=1.0 => p_red=1.0
        [InlineData(1.5f, 0.625f)] // dr=1.5 => p_red = 1 / (1 + 1.2 * 0.5) = 1 / 1.6 = 0.625
        [InlineData(3.0f, 0.294117f)] // dr=3.0 => p_red = 1 / (1 + 1.2 * 2.0) = 1 / 3.4 = 0.294117
        public void CalculateReductionFactor_IsMonotoneAndCorrect(float dr, float expectedRed)
        {
            var p_red = CombatEvaluator.CalculateReductionFactor(dr, 1.2f);
            Assert.Equal(expectedRed, p_red, 5);
        }

        [Fact]
        public void CalculateLosses_CorrectlyAppliesFactors()
        {
            var config = MatchConfig.Default;
            config.Battles.CalculationConstants.WinnerFactor = 0.5f;
            config.Battles.CalculationConstants.LoserFactor = 1.0f;
            config.Battles.CalculationConstants.BattleIntensity = 1.0f;

            // Case 1: Balanced (p_red = 1.0)
            // pWinner = 10, pLoser = 10, pRed = 1.0
            // Winner: (10 * 1.0) * 1.0 * 0.5 = 5.0
            // Loser: 10 * 1.0 * 1.0 = 10.0
            var (wLoss1, lLoss1) = CombatEvaluator.CalculateLosses(10f, 10f, 1.0f, config);
            Assert.Equal(5.0f, wLoss1);
            Assert.Equal(10.0f, lLoss1);

            // Case 2: Superior Winner (p_red = 0.5)
            // pWinner = 20, pLoser = 10, pRed = 0.5
            // Winner: (10 * 0.5) * 1.0 * 0.5 = 2.5
            // Loser: 20 * 1.0 * 1.0 = 20.0
            var (wLoss2, lLoss2) = CombatEvaluator.CalculateLosses(20f, 10f, 0.5f, config);
            Assert.Equal(2.5f, wLoss2);
            Assert.Equal(20.0f, lLoss2);
        }

        [Fact]
        public void DistributeLosses_RemovesPomsCorrectly()
        {
            var owner = Guid.NewGuid();
            var team = new PlayerTeamState();
            team.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = owner, Type = PomType.FIRE });
            team.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = owner, Type = PomType.WATER });

            // 11 EP Loss (Fire=6, Water=4). Should remove both.
            var removed = CombatEvaluator.DistributeLosses(team, 11f, _config, new Random(42));

            Assert.Equal(2, removed.Count);
            Assert.Equal(0, team.TotalCount);
        }

        [Fact]
        public void DistributeLosses_RemovesPomWithSmallRemainingLoss()
        {
            var owner = Guid.NewGuid();
            var team = new PlayerTeamState();
            team.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = owner, Type = PomType.FIRE }); // 6 EP

            // Only 1 EP Loss, but Pom should still be removed
            var removed = CombatEvaluator.DistributeLosses(team, 1f, _config, new Random());

            Assert.Single(removed);
            Assert.Equal(0, team.TotalCount);
        }

        [Fact]
        public void DistributeLosses_ReturnsEmptyWhenNoLossOrEmptyTeam()
        {
            var team = new PlayerTeamState();
            var removedEmpty = CombatEvaluator.DistributeLosses(team, 10f, _config, new Random());
            
            team.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = Guid.NewGuid(), Type = PomType.FIRE });
            var removedNoLoss = CombatEvaluator.DistributeLosses(team, 0f, _config, new Random());

            Assert.Empty(removedEmpty);
            Assert.Empty(removedNoLoss);
        }
    }
}
