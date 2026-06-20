using PomomonAI.MCTS;
using PomomonShared.Models;

namespace PomomonAI.Tests.MCTS;

public class MctsSearchStatsTests
{
    [Fact]
    public void GetLogTable_FormatsCorrectly()
    {
        var stats = new MctsSearchStats
        {
            Round = 4,
            Phase = PhaseType.FIGHT_PHASE,
            TimeTakenMs = 123.456,
            Threads = 8,
            Iterations = 1000,
            MaxDepth = 15,
            NodesCreated = 5000,
            BestValue = 0.98765,
        };

        var table = stats.GetLogTable();

        Assert.Contains("Round 4 - FIGHT_PHASE", table);
        Assert.Contains("123.46", table);
        Assert.Contains("8", table);
        Assert.Contains("1000", table);
        Assert.Contains("15", table);
        Assert.Contains("5000", table);
        Assert.Contains("0.9877", table); // BestValue rounded to 4 decimals
    }
}
