using System.Text.Json;
using PomomonAI.Tools;

namespace PomomonAI.Core;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public partial class GameManager
{
    /// <summary>
    /// Completes tracking of stats before saving them.
    /// </summary>
    public void CompleteStats() =>
        _statsTracker.RecordMatchStats(
            _gameStats,
            JsonSerializer.Serialize(_weights),
            _state.MatchConfig,
            _state.Players,
            _state.PlayerId
        );

    private static bool IsRunningInDocker()
    {
        if (Environment.GetEnvironmentVariable("POMOMON_FORCE_STATS_ENABLED") == "true")
            return false;

        return Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true"
            || File.Exists("/.dockerenv");
    }

    /// <summary>
    /// Saves the accumulated MCTS statistics to a CSV file.
    /// </summary>
    public void SaveStatistics()
    {
        try
        {
            if (_gameStats.Count == 0 || IsRunningInDocker())
                return;

            string dir = Path.Combine(Directory.GetCurrentDirectory(), "stats");
            Directory.CreateDirectory(dir);

            string filename = $"mcts_stats_C{_config.ComplexityFactor}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            string path = Path.Combine(dir, filename);

            using var writer = new StreamWriter(path);
            writer.WriteLine("Round,Phase,TimeTakenMs,Threads,Iterations,MaxDepth,NodesCreated,BestValue");
            foreach (var stat in _gameStats)
            {
                writer.WriteLine(
                    $"{stat.Round},{stat.Phase},{stat.TimeTakenMs.ToString(System.Globalization.CultureInfo.InvariantCulture)},{stat.Threads},{stat.Iterations},{stat.MaxDepth},{stat.NodesCreated},{stat.BestValue.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
                );
            }
            Log.Info($"[GameManager] MCTS statistics saved to {path}");
        }
        catch (Exception ex)
        {
            Log.Warning($"[GameManager] Failed to save statistics: {ex.Message}");
        }
    }
}
