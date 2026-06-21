using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class SimCombatEvaluatorTests
{
    private readonly MatchConfig _config = MatchConfig.Default;

    public SimCombatEvaluatorTests()
    {
        SimCombatEvaluator.ClearCache();
        SimGameState.TerrainTypeMap = new Dictionary<(int, int), TerrainType>();
    }

    [Fact]
    public void ResolveCombat_NoPoms_ReturnsEarly()
    {
        var state = Helpers.CreateEmptyState(PhaseType.FIGHT_PHASE, 2, 10, 10);
        state.PomCount = 0;

        var action = new Action
        {
            Type = ActionType.Fighting,
            FightTargetId = (short)Random.Shared.Next(1, 10000),
            FightX = 0,
            FightY = 0
        };

        SimCombatEvaluator.ResolveCombat(ref state, (short)Random.Shared.Next(1, 10000), ref action, _config, new Random(42));

        Assert.Equal(0, state.PomCount);
    }

    [Theory]
    [InlineData(10, 5, true)] // Superior winner
    [InlineData(10, 10, false)] // Balanced -> tie goes to defender (false)
    [InlineData(5, 10, false)] // Attacker loses
    public void ResolveCombat_EvaluatesCorrectlyAndRemovesPoms(int attStrength, int defStrength, bool expectedAttackerWins)
    {
        short attackerId = (short)Random.Shared.Next(1, 10000);
        short defenderId = (short)Random.Shared.Next(1, 10000);
        var customConfig = MatchConfig.Default;
        customConfig.Poms[PomType.FIRE].Strength = attStrength; // Used by attacker
        customConfig.Poms[PomType.PLANT].Strength = defStrength; // Used by defender

        customConfig.Battles.CalculationConstants.Efficiency.Advantage = 1.0f;
        customConfig.Battles.CalculationConstants.Efficiency.Disadvantage = 1.0f;
        customConfig.Battles.CalculationConstants.Terrain.Shared = 1.0f;
        customConfig.Battles.CalculationConstants.Terrain.Unique = 1.0f;
        customConfig.Battles.CalculationConstants.DefenderBonus = 1.0f;
        customConfig.Battles.CalculationConstants.WinnerFactor = 0.1f;
        customConfig.Battles.CalculationConstants.LoserFactor = 1.0f;

        var state = Helpers.CreateEmptyState(PhaseType.FIGHT_PHASE, 2, 20, 10);

        // Attacker has 10 Fire poms
        for (int i = 0; i < 10; i++)
        {
            state.Poms[state.PomCount++] = new SimPom { OwnerId = attackerId, Type = PomType.FIRE, X = 1, Y = 1 };
        }

        // Defender has 10 Plant poms
        for (int i = 0; i < 10; i++)
        {
            state.Poms[state.PomCount++] = new SimPom { OwnerId = defenderId, Type = PomType.PLANT, X = 1, Y = 1 };
        }

        var action = new Action
        {
            Type = ActionType.Fighting,
            FightTargetId = defenderId,
            FightX = 1,
            FightY = 1
        };

        SimGameState.TerrainTypeMap[(1, 1)] = TerrainType.SAVANNA;

        int initialTotal = state.PomCount;

        SimCombatEvaluator.ResolveCombat(ref state, attackerId, ref action, customConfig, new Random(42));

        // Assert losses were applied
        Assert.True(state.PomCount < initialTotal, "Poms should be removed after combat");

        int attRemaining = 0, defRemaining = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == attackerId) attRemaining++;
            else if (state.Poms[i].OwnerId == defenderId) defRemaining++;
        }

        if (expectedAttackerWins)
            Assert.True(attRemaining > defRemaining, "Attacker should have more remaining poms if they won");
        else
            Assert.True(defRemaining > attRemaining, "Defender should have more remaining poms if they won (or tied)");
    }

    [Fact]
    public void ResolveCombat_CanyonExampleFromLastenheft()
    {
        var customConfig = MatchConfig.Default;
        customConfig.Battles.CalculationConstants.Efficiency.Advantage = 1.25f;
        customConfig.Battles.CalculationConstants.Efficiency.Disadvantage = 0.85f;
        customConfig.Battles.CalculationConstants.Terrain.Shared = 1.15f;
        customConfig.Battles.CalculationConstants.Terrain.Unique = 1.3f;

        customConfig.Poms[PomType.FIRE].Strength = 7;
        customConfig.Poms[PomType.WATER].Strength = 5;
        customConfig.Poms[PomType.PLANT].Strength = 6;

        short attackerId = (short)Random.Shared.Next(1, 10000);
        short defenderId = (short)Random.Shared.Next(1, 10000);

        var state = Helpers.CreateEmptyState(PhaseType.FIGHT_PHASE, 2, 30, 10);

        // Team A (Attacker): 6 Fire, 2 Water
        for (int i = 0; i < 6; i++)
            state.Poms[state.PomCount++] = new SimPom { OwnerId = attackerId, Type = PomType.FIRE, X = 2, Y = 2 };
        for (int i = 0; i < 2; i++)
            state.Poms[state.PomCount++] = new SimPom { OwnerId = attackerId, Type = PomType.WATER, X = 2, Y = 2 };

        // Team B (Defender): 1 Fire, 1 Water, 5 Plant
        state.Poms[state.PomCount++] = new SimPom { OwnerId = defenderId, Type = PomType.FIRE, X = 2, Y = 2 };
        state.Poms[state.PomCount++] = new SimPom { OwnerId = defenderId, Type = PomType.WATER, X = 2, Y = 2 };
        for (int i = 0; i < 5; i++)
            state.Poms[state.PomCount++] = new SimPom { OwnerId = defenderId, Type = PomType.PLANT, X = 2, Y = 2 };

        SimGameState.TerrainTypeMap[(2, 2)] = TerrainType.CANYON;

        var action = new Action
        {
            Type = ActionType.Fighting,
            FightTargetId = defenderId,
            FightX = 2,
            FightY = 2
        };

        int initialAtt = 8;
        int initialDef = 7;

        SimCombatEvaluator.ResolveCombat(ref state, attackerId, ref action, customConfig, new Random(42));

        int attRemaining = 0, defRemaining = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == attackerId) attRemaining++;
            else if (state.Poms[i].OwnerId == defenderId) defRemaining++;
        }

        Assert.True(initialAtt > attRemaining || initialDef > defRemaining, "Combat should have resulted in some losses");
    }

    [Fact]
    public void DistributeLosses_DepletesAllPomsIfLossTooHigh()
    {
        short attackerId = (short)Random.Shared.Next(1, 10000);
        short defenderId = (short)Random.Shared.Next(1, 10000);
        var customConfig = MatchConfig.Default;
        // Make attacker super strong
        customConfig.Poms[PomType.FIRE].Strength = 1000;

        var state = Helpers.CreateEmptyState(PhaseType.FIGHT_PHASE, 2, 10, 10);
        state.Poms[state.PomCount++] = new SimPom { OwnerId = attackerId, Type = PomType.FIRE, X = 0, Y = 0 };
        state.Poms[state.PomCount++] = new SimPom { OwnerId = defenderId, Type = PomType.PLANT, X = 0, Y = 0 };

        var action = new Action { Type = ActionType.Fighting, FightTargetId = defenderId, FightX = 0, FightY = 0 };
        SimGameState.TerrainTypeMap[(0, 0)] = TerrainType.SAVANNA;

        SimCombatEvaluator.ResolveCombat(ref state, attackerId, ref action, customConfig, new Random(42));

        // Defender Pom should be gone
        int defRemaining = 0;
        for (int i = 0; i < state.PomCount; i++)
            if (state.Poms[i].OwnerId == defenderId) defRemaining++;

        Assert.Equal(0, defRemaining);
    }
}
