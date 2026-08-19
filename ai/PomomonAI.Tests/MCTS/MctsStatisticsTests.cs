using PomomonAI.MCTS;

namespace PomomonAI.Tests.DUCT;

public class MctsStatisticsTests
{
    [Fact]
    public void InitialState_HasZeroVisitsAndReward()
    {
        var stats = new MctsStatistics();
        Assert.Equal(0, stats.Visits);
        Assert.Equal(0f, stats.TotalReward);
        Assert.Equal(0f, stats.AverageReward);
    }

    [Theory]
    [InlineData(1.0f, 1, 1.0f, 1.0f)]
    [InlineData(0.5f, 1, 0.5f, 0.5f)]
    [InlineData(-1.0f, 1, -1.0f, -1.0f)]
    public void AddResult_UpdatesStatisticsCorrectly(float reward, int expectedVisits, float expectedTotalReward, float expectedAverageReward)
    {
        var stats = new MctsStatistics();
        stats.AddResult(reward);

        Assert.Equal(expectedVisits, stats.Visits);
        Assert.Equal(expectedTotalReward, stats.TotalReward);
        Assert.Equal(expectedAverageReward, stats.AverageReward);
    }

    [Theory]
    [InlineData(new float[] { 1f, 1f }, 2, 2f, 1f)]
    [InlineData(new float[] { 1f, -1f }, 2, 0f, 0f)]
    [InlineData(new float[] { 0.5f, 0.2f, 0.8f }, 3, 1.5f, 0.5f)]
    public void AddMultipleResults_CalculatesCorrectAverages(float[] rewards, int expectedVisits, float expectedTotalReward, float expectedAverageReward)
    {
        var stats = new MctsStatistics();
        foreach (var reward in rewards)
        {
            stats.AddResult(reward);
        }

        Assert.Equal(expectedVisits, stats.Visits);
        Assert.Equal(expectedTotalReward, stats.TotalReward, precision: 5);
        Assert.Equal(expectedAverageReward, stats.AverageReward, precision: 5);
    }
}
