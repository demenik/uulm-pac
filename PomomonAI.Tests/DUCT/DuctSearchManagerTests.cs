using PomomonAI.DUCT;
using PomomonAI.State;
using PomomonShared.Models;
using System.Diagnostics;

namespace PomomonAI.Tests.DUCT;

public class DuctSearchManagerTests
{
    private static SimGameState CreateDummyState()
    {
        var state = Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 1, 4, 0);
        state.Player = new SimPlayer { PlayerId = Guid.NewGuid(), OwnedBerries = 10 };
        return state;
    }

    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    [InlineData(100)]
    public void Search_RespectsTimeLimit(int expectedMs)
    {
        // Arrange
        var manager = new DuctSearchManager(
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
        var manager = new DuctSearchManager(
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
}
