using System.Globalization;
using PomomonAI.Configuration;

namespace PomomonAI.Tools;

/// <summary>
/// Tracks statistics for the current AI process.
/// Registered as a Singleton via DI.
/// </summary>
public partial class GameStatisticsTracker
{
    private readonly string _filePath;

    private static bool IsRunningInDocker()
    {
        if (Environment.GetEnvironmentVariable("POMOMON_FORCE_STATS_ENABLED") == "true")
            return false;

        return Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true"
            || File.Exists("/.dockerenv");
    }

    // Session-level stats
    /// <summary> Gets the total number of games played. </summary>
    public int TotalGamesPlayed { get; private set; }
    /// <summary> Gets the total number of games won. </summary>
    public int TotalGamesWon { get; private set; }

    // Match-level stats
    /// <summary> Gets or sets whether the game was won. </summary>
    public bool GameWon { get; set; }
    /// <summary> Gets or sets the reason for winning. </summary>
    public string WinReason { get; set; } = "";
    /// <summary> Gets or sets the used weights. </summary>
    public string UsedWeights { get; set; } = "";
    /// <summary> Gets or sets the number of rounds played. </summary>
    public int RoundsPlayed { get; set; }
    /// <summary> Gets or sets the maximum number of rounds. </summary>
    public int MaxRounds { get; set; }

    /// <summary> Gets or sets the number of fights won. </summary>
    public int FightsWon { get; set; }
    /// <summary> Gets or sets the number of fights lost. </summary>
    public int FightsLost { get; set; }

    /// <summary> Gets or sets the number of bought poms. </summary>
    public int BoughtPoms { get; set; }
    /// <summary> Gets or sets the number of fled poms. </summary>
    public int FledPoms { get; set; }
    /// <summary> Gets or sets the number of lost poms. </summary>
    public int LostPoms { get; set; }
    /// <summary> Gets or sets the number of generated berries. </summary>
    public int GeneratedBerries { get; set; }

    /// <summary> Gets or sets the number of bought water poms. </summary>
    public int BoughtWater { get; set; }
    /// <summary> Gets or sets the number of bought fire poms. </summary>
    public int BoughtFire { get; set; }
    /// <summary> Gets or sets the number of bought plant poms. </summary>
    public int BoughtPlant { get; set; }

    /// <summary> Gets or sets the average calculation time in milliseconds. </summary>
    public float AvgCalcTimeMs { get; set; }
    /// <summary> Gets or sets the average MCTS depth. </summary>
    public float AvgMctsDepth { get; set; }
    /// <summary> Gets or sets the average MCTS score. </summary>
    public float AvgMctsScore { get; set; }

    /// <summary> Gets or sets the total number of opponents. </summary>
    public int TotalOpponents { get; set; }
    /// <summary> Gets or sets the number of AI opponents. </summary>
    public int AiOpponents { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="GameStatisticsTracker"/> class.
    /// </summary>
    public GameStatisticsTracker(AIConfig config)
    {
        if (IsRunningInDocker())
        {
            _filePath = string.Empty;
            return;
        }

        string dir = Path.Combine(Directory.GetCurrentDirectory(), "stats");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, $"game_stats_C{config.ComplexityFactor}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        try
        {
            using var writer = new StreamWriter(_filePath);
            writer.WriteLine(
                "Timestamp,GameWon,WinReason,UsedWeights,RoundsPlayed,MaxRounds,WinRate,FightsWon,FightsLost,BoughtPoms,FledPoms,LostPoms,GeneratedBerries,MostUsedPomType,AvgCalcTimeMs,AvgMctsDepth,AvgMctsScore,TotalOpponents,AiOpponents"
            );
        }
        catch (Exception ex)
        {
            Log.Warning($"[GameStatisticsTracker] Failed to create {_filePath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Commits the current match stats to the CSV file and resets them for the next game.
    /// </summary>
    public void Commit()
    {
        TotalGamesPlayed++;
        if (GameWon)
            TotalGamesWon++;

        string winRate =
            TotalGamesPlayed > 0
                ? $"{((float)TotalGamesWon / TotalGamesPlayed).ToString("P2", CultureInfo.InvariantCulture)}"
                : 0f.ToString("P2", CultureInfo.InvariantCulture);

        string mostUsedPomType = "None";
        int max = Math.Max(BoughtWater, Math.Max(BoughtFire, BoughtPlant));
        if (max > 0)
        {
            if (max == BoughtWater)
                mostUsedPomType = "Water";
            else if (max == BoughtFire)
                mostUsedPomType = "Fire";
            else if (max == BoughtPlant)
                mostUsedPomType = "Plant";
        }

        string timestamp = DateTime.Now.ToString("s");

        if (!string.IsNullOrEmpty(_filePath))
        {
            try
            {
                using var writer = new StreamWriter(_filePath, true);
                writer.WriteLine(
                    $"{timestamp},{GameWon},{WinReason},\"{UsedWeights.Replace("\"", "\"\"")}\",{RoundsPlayed},{MaxRounds},{winRate},{FightsWon},{FightsLost},{BoughtPoms},{FledPoms},{LostPoms},{GeneratedBerries},{mostUsedPomType},{AvgCalcTimeMs.ToString(System.Globalization.CultureInfo.InvariantCulture)},{AvgMctsDepth.ToString(System.Globalization.CultureInfo.InvariantCulture)},{AvgMctsScore.ToString(System.Globalization.CultureInfo.InvariantCulture)},{TotalOpponents},{AiOpponents}"
                );
            }
            catch (Exception ex)
            {
                Log.Warning($"[GameStatisticsTracker] Failed to write to {_filePath}: {ex.Message}");
            }
        }

        ResetMatchStats();
    }

    private void ResetMatchStats()
    {
        GameWon = false;
        WinReason = "";
        UsedWeights = "";
        RoundsPlayed = 0;
        MaxRounds = 0;
        FightsWon = 0;
        FightsLost = 0;
        BoughtPoms = 0;
        FledPoms = 0;
        LostPoms = 0;
        GeneratedBerries = 0;
        BoughtWater = 0;
        BoughtFire = 0;
        BoughtPlant = 0;
        AvgCalcTimeMs = 0;
        AvgMctsDepth = 0;
        AvgMctsScore = 0;
        TotalOpponents = 0;
        AiOpponents = 0;
    }
}
