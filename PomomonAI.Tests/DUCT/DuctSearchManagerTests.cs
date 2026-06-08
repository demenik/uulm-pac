using PomomonAI.DUCT;
using System.Diagnostics;

namespace PomomonAI.Tests.DUCT;

public class DuctSearchManagerTests
{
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
        var sw = Stopwatch.StartNew();
        manager.Search();
        sw.Stop();

        // Assert
        Assert.True(sw.ElapsedMilliseconds >= expectedMs - 15, $"Execution was too fast. Expected ~{expectedMs}ms but took {sw.ElapsedMilliseconds}ms");
        Assert.True(sw.ElapsedMilliseconds <= expectedMs + 25, $"Execution took too long. Expected ~{expectedMs}ms but took {sw.ElapsedMilliseconds}ms");
    }
}
