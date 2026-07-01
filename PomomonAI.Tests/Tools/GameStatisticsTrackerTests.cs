using PomomonAI.Configuration;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Tests.Tools;

public class GameStatisticsTrackerTests : IDisposable
{
    private readonly AIConfig _config;
    private readonly string _testDir;
    private readonly string _originalDir;

    public GameStatisticsTrackerTests()
    {
        Environment.SetEnvironmentVariable("POMOMON_FORCE_STATS_ENABLED", "true");
        _config = new AIConfig { ComplexityFactor = 1 };
        _originalDir = Directory.GetCurrentDirectory();
        _testDir = Path.Combine(Path.GetTempPath(), "PomomonAI_TrackerTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_testDir);
        Directory.SetCurrentDirectory(_testDir);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("POMOMON_FORCE_STATS_ENABLED", null);
        Directory.SetCurrentDirectory(_originalDir);

        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, true);
    }

    [Fact]
    public void Constructor_CreatesFileAndHeader()
    {
        var tracker = new GameStatisticsTracker(_config);

        string statsDir = Path.Combine(_testDir, "stats");
        Assert.True(Directory.Exists(statsDir));

        var files = Directory.GetFiles(statsDir, "*.csv");
        Assert.Single(files);

        string content = File.ReadAllText(files[0]);
        Assert.Contains("Timestamp,GameWon,WinReason", content);
    }

    [Fact]
    public void Commit_WritesDataAndResetsMatchStats()
    {
        var tracker = new GameStatisticsTracker(_config);

        tracker.GameWon = true;
        tracker.WinReason = "Dominance";
        tracker.BoughtPoms = 5;
        tracker.BoughtWater = 3; // Make Water the most used

        tracker.Commit();

        Assert.Equal(1, tracker.TotalGamesPlayed);
        Assert.Equal(1, tracker.TotalGamesWon);

        // Check if match stats are reset
        Assert.False(tracker.GameWon);
        Assert.Equal("", tracker.WinReason);
        Assert.Equal(0, tracker.BoughtPoms);
        Assert.Equal(0, tracker.BoughtWater);

        string statsDir = Path.Combine(_testDir, "stats");
        var file = Directory.GetFiles(statsDir, "*.csv").First();
        var lines = File.ReadAllLines(file);

        Assert.Equal(2, lines.Length); // Header + 1 Data line
        Assert.Contains("True", lines[1]); // GameWon
        Assert.Contains("Dominance", lines[1]); // WinReason
        Assert.Contains("Water", lines[1]); // Most used pom type
        Assert.Contains("100.00 %", lines[1]); // WinRate
    }

    [Fact]
    public void RecordPhaseStart_UpdatesRoundsPlayed()
    {
        var tracker = new GameStatisticsTracker(_config);

        tracker.RecordPhaseStart(
            new PhaseStartData
            {
                Round = 5,
                Phase = PhaseType.MOVEMENT_PHASE,
                ActionEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                PhaseEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            }
        );
        Assert.Equal(5, tracker.RoundsPlayed);

        // Should not decrease
        tracker.RecordPhaseStart(
            new PhaseStartData
            {
                Round = 3,
                Phase = PhaseType.MOVEMENT_PHASE,
                ActionEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                PhaseEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            }
        );
        Assert.Equal(5, tracker.RoundsPlayed);
    }

    [Fact]
    public void RecordSupplyUpdate_UpdatesGeneratedBerries()
    {
        var tracker = new GameStatisticsTracker(_config);
        var myId = Guid.NewGuid();

        var update = new SupplyUpdateData
        {
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo
                {
                    PlayerId = myId,
                    Gained = 15,
                    Spent = 0,
                    Total = 0,
                },
                new BerryInfo
                {
                    PlayerId = Guid.NewGuid(),
                    Gained = 5,
                    Spent = 0,
                    Total = 0,
                },
            },
            Poms = new List<Pom>(),
        };

        tracker.RecordSupplyUpdate(update, myId);
        Assert.Equal(15, tracker.GeneratedBerries);
    }

    [Fact]
    public void RecordMatchStats_UpdatesAverageStats()
    {
        var tracker = new GameStatisticsTracker(_config);

        var statsList = new List<PomomonAI.MCTS.MctsSearchStats>
        {
            new PomomonAI.MCTS.MctsSearchStats
            {
                TimeTakenMs = 100,
                MaxDepth = 5,
                BestValue = 10,
            },
            new PomomonAI.MCTS.MctsSearchStats
            {
                TimeTakenMs = 200,
                MaxDepth = 15,
                BestValue = 20,
            },
        };

        var config = MatchConfig.Default;

        var players = new List<PlayerEntry>
        {
            new PlayerEntry
            {
                PlayerId = Guid.NewGuid(),
                Role = PlayerRole.PLAYER,
                Name = "P1",
                Character = 0,
            },
            new PlayerEntry
            {
                PlayerId = Guid.NewGuid(),
                Role = PlayerRole.AI,
                Name = "AI1",
                Character = 0,
            },
            new PlayerEntry
            {
                PlayerId = Guid.NewGuid(),
                Role = PlayerRole.AI,
                Name = "AI2",
                Character = 0,
            },
        };

        tracker.RecordMatchStats(statsList, "weights1", config, players, players[0].PlayerId);

        Assert.Equal(150, tracker.AvgCalcTimeMs);
        Assert.Equal(10, tracker.AvgMctsDepth);
        Assert.Equal(15, tracker.AvgMctsScore);
        Assert.Equal("weights1", tracker.UsedWeights);
        Assert.Equal(config.Match.MaxRounds, tracker.MaxRounds);
        Assert.Equal(2, tracker.TotalOpponents);
        Assert.Equal(2, tracker.AiOpponents);
    }
}
