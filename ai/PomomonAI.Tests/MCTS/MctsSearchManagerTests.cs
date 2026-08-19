using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;
using System.Diagnostics;

namespace PomomonAI.Tests.DUCT;

public class MctsSearchManagerTests
{
    private static SimGameState CreateDummyState()
    {
        var state = Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 1, 4, 0);
        state.Player = new SimPlayer { PlayerId = (short)Random.Shared.Next(1, 10000), OwnedBerries = 10 };
        return state;
    }

    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    [InlineData(100)]
    public void Search_RespectsTimeLimit(int expectedMs)
    {
        // Arrange
        var manager = new MctsSearchManager(
            timeLimitMs: expectedMs,
            batchSize: 100,
            threadCount: 1,
            maxNodesPerTree: 100
        );

        // Act
        var state = CreateDummyState();

        var sw = Stopwatch.StartNew();
        manager.Search(ref state, state.Player.PlayerId, MatchConfig.Default, BoardConfig.Default);
        sw.Stop();

        // Assert
        Assert.True(sw.ElapsedMilliseconds >= expectedMs - 15, $"Execution was too fast. Expected ~{expectedMs}ms but took {sw.ElapsedMilliseconds}ms");
        Assert.True(sw.ElapsedMilliseconds <= expectedMs + 25, $"Execution took too long. Expected ~{expectedMs}ms but took {sw.ElapsedMilliseconds}ms");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void Search_MultipleThreads_CompletesWithinTimeLimit(int threadCount)
    {
        var manager = new MctsSearchManager(
            timeLimitMs: 50,
            batchSize: 100,
            threadCount: threadCount,
            maxNodesPerTree: 100
        );

        var state = CreateDummyState();

        var sw = Stopwatch.StartNew();
        manager.Search(ref state, state.Player.PlayerId, MatchConfig.Default, BoardConfig.Default);
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds <= 150, $"Multi-threaded search took too long with {threadCount} threads: {sw.ElapsedMilliseconds}ms");
    }

    [Fact]
    public void Search_ReallocatesWhenStateGrows()
    {
        var manager = new MctsSearchManager(
            timeLimitMs: 10,
            batchSize: 100,
            threadCount: 1,
            maxNodesPerTree: 100
        );

        var state1 = CreateDummyState();
        manager.Search(ref state1, state1.Player.PlayerId, MatchConfig.Default, BoardConfig.Default);

        // Make state2 larger to trigger reallocation
        var state2 = CreateDummyState();
        state2.Poms = new SimPom[10]; // Was 4
        state2.Enemies = new SimPlayer[5]; // Was 1
        state2.Territories = new SimTerritory[5]; // Was 0

        manager.Search(ref state2, state2.Player.PlayerId, MatchConfig.Default, BoardConfig.Default);

        // As long as it doesn't throw, reallocation succeeded and no out of bounds occurred.
        Assert.True(true);
    }
}
