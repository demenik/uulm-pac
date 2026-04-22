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
        public void CalculateRawAttackPower_MixedTeam()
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

            var power = CombatEvaluator.CalculateRawAttackPower(
                attackerTeam,
                defenderDist,
                _config
            );

            // Calculation: 1 * 7 * Advantage (1.5) = 10.5
            Assert.Equal(10.5f, power);
        }
    }
}
