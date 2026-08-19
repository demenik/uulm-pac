using System.Text.Json;
using PomomonAI.Configuration;
using PomomonAI.MCTS;
using PomomonShared.Models;

namespace PomomonAI.Tools;

/// <summary>
/// Tool for running local AI matches without network connections.
/// </summary>
public static partial class ArenaRunner
{
    /// <summary>
    /// Executes the arena mode based on the configuration.
    /// </summary>
    /// <param name="config">The AI configuration object.</param>
    public static async Task RunAsync(AIConfig config)
    {
        MctsSearchManager.EnableLogging = false;

        string mode = config.Arena?.ToLower() ?? "baseline";

        string matchConfigPath =
            config.ArenaRuleset
            ?? Path.Combine("config", "pac-server", "games", "partie_short_duration.json");
        string boardConfigPath =
            config.ArenaBoard
            ?? Path.Combine("config", "pac-server", "boards", "board_3_teams.json");

        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        MatchConfig matchConfig =
            JsonSerializer.Deserialize<MatchConfig>(File.ReadAllText(matchConfigPath), jsonOptions)
            ?? MatchConfig.Default;
        BoardConfig boardConfig =
            JsonSerializer.Deserialize<BoardConfig>(File.ReadAllText(boardConfigPath), jsonOptions)
            ?? BoardConfig.Default;

        if (mode == "weights")
            RunEvolution(matchConfig, boardConfig);
        else
            RunBaseline(matchConfig, boardConfig);

        await Task.CompletedTask;
    }

}

