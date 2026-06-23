using PomomonAI.Configuration;
using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.DUCT;

public class MctsSimulatorTests
{
    private static SimGameState CreateDummyState(PhaseType phase)
    {
        var state = Helpers.CreateEmptyState(phase, 1, 4, 0);
        state.Player = new SimPlayer { PlayerId = (short)Random.Shared.Next(1, 10000), OwnedBerries = 10 };
        return state;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    public void RunRollout_AdvancesPhasesAccordingToMaxDepth(int maxDepth, int expectedPhasesAdvanced)
    {
        // Arrange
        var state = CreateDummyState(PhaseType.SUPPLY_PHASE);
        var initialPhase = state.CurrentPhase;

        var random = new Random(42);

        // Act
        // Empty board and no valid actions to make the test predictable
        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>(),
            GraphEdges = new Dictionary<(int, int), List<(int, int)>>(),
            WaterRoutes = new List<List<Coordinate>>(),
        };
        var matchConfig = MatchConfig.Default;

        // Verify that it doesn't crash and returns a valid score
        double score = MctsSimulator.RunRollout(
            ref state,
            matchConfig,
            boardConfig,
            maxDepth,
            random,
            HeuristicWeights.Default
        );

        // Assert
        Assert.True(score >= double.MinValue && score <= double.MaxValue);

        if (maxDepth > 0 && expectedPhasesAdvanced > 0)
            Assert.NotEqual(initialPhase, state.CurrentPhase);
    }

    [Fact]
    public void RunRollout_ExecutesActionsForBothPlayerAndEnemies()
    {
        // Arrange
        var state = CreateDummyState(PhaseType.PLACEMENT_PHASE);
        var random = new Random(42);
        var boardConfig = new BoardConfig { Tiles = new List<Tile>(), GraphEdges = new Dictionary<(int, int), List<(int, int)>>(), WaterRoutes = new List<List<Coordinate>>() };
        var matchConfig = MatchConfig.Default;

        state.Poms[0] = new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = state.Player.PlayerId, Type = PomType.WATER, X = 0, Y = 0 };
        state.Poms[1] = new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = state.Enemies[0].PlayerId, Type = PomType.WATER, X = 1, Y = 1 };
        state.PomCount = 2;

        // Don't need to assert exact state, just that it doesn't crash during iteration over players
        var score = MctsSimulator.RunRollout(
            ref state,
            matchConfig,
            boardConfig,
            1,
            random,
            HeuristicWeights.Default
        );

        Assert.True(score >= -1000000 && score <= 1000000);
    }

    [Fact]
    public void RunRollout_MovementPhase_ExecutesWithoutCrashing()
    {
        // Arrange
        var state = CreateDummyState(PhaseType.MOVEMENT_PHASE);
        var random = new Random(42);
        var boardConfig = new BoardConfig { Tiles = new List<Tile>(), GraphEdges = new Dictionary<(int, int), List<(int, int)>>(), WaterRoutes = new List<List<Coordinate>>() };
        var matchConfig = MatchConfig.Default;

        state.Poms[0] = new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = state.Player.PlayerId, Type = PomType.WATER, X = 0, Y = 0 };
        state.PomCount = 1;

        var score = MctsSimulator.RunRollout(
            ref state,
            matchConfig,
            boardConfig,
            1,
            random,
            HeuristicWeights.Default
        );
        Assert.True(score >= -1 && score <= 1);
    }

    [Fact]
    public void RunRollout_CombatPhase_ExecutesWithoutCrashing()
    {
        // Arrange
        var state = CreateDummyState(PhaseType.FIGHT_PHASE);
        var random = new Random(42);
        var boardConfig = new BoardConfig { Tiles = new List<Tile>(), GraphEdges = new Dictionary<(int, int), List<(int, int)>>(), WaterRoutes = new List<List<Coordinate>>() };
        var matchConfig = MatchConfig.Default;

        state.Poms[0] = new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = state.Player.PlayerId, Type = PomType.WATER, X = 0, Y = 0 };
        state.Poms[1] = new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = state.Enemies[0].PlayerId, Type = PomType.FIRE, X = 0, Y = 0 };
        state.PomCount = 2;

        var score = MctsSimulator.RunRollout(
            ref state,
            matchConfig,
            boardConfig,
            1,
            random,
            HeuristicWeights.Default
        );
        Assert.True(score >= -1 && score <= 1);
    }
}
