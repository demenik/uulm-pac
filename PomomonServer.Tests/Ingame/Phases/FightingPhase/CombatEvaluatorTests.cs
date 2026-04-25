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
    }
}
