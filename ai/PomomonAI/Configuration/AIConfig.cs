using CommandLine;

namespace PomomonAI.Configuration;

/// <summary>
/// Contains the configuration data for the AI client, including Server URL and AI Name.
/// </summary>
public class AIConfig
{
    /// <summary>
    /// The full WebSocket URL of the game server (e.g., wss://pac-server.de:443).
    /// </summary>
    [Option('u', "url", Required = false, HelpText = "The full WebSocket URL of the game server (e.g., wss://pac-server.de:443).")]
    public string ServerUrl { get; set; } = "wss://pac-server.de:443";

    /// <summary>
    /// The display name of the AI. Default is "KI-Team-04".
    /// </summary>
    [Option('n', "name", Required = false, HelpText = "The display name of the AI.")]
    public string Name { get; set; } = "KI-Team-04";

    /// <summary>
    /// The complexity factor of the AI, from 1 to 10. Default is 10.
    /// </summary>
    [Option('c', "complexity", Required = false, HelpText = "The complexity factor of the AI, from 1 to 10.")]
    public int ComplexityFactor { get; set; } = 10;

    /// <summary>
    /// If true, the AI will execute random valid moves instead of running MCTS.
    /// </summary>
    [Option('r', "random", Required = false, HelpText = "Use random decision logic instead of MCTS.")]
    public bool RandomMode { get; set; }

    /// <summary>
    /// Optional specific Session ID to join. If not provided, an algorithmic selection is used.
    /// </summary>
    [Option('s', "session", Required = false, HelpText = "Optional Session ID to join directly.")]
    public Guid? SessionId { get; set; }

    /// <summary>
    /// Optional scenario for benchmarking. If set, AI will run an isolated benchmark and not connect to a server.
    /// </summary>
    [Option('b', "benchmark", Required = false, HelpText = "Run isolated benchmark for a given scenario (e.g., 'simple', 'difficult', 'phase1') instead of connecting to server.")]
    public string? Benchmark { get; set; }

    /// <summary>
    /// Run isolated arena matches ('baseline' or 'weights') without connecting to a server.
    /// </summary>
    [Option('a', "arena", Required = false, HelpText = "Run local arena ('baseline' or 'weights').")]
    public string? Arena { get; set; }

    /// <summary>
    /// The board config file name for the arena mode (e.g. 'board_3_teams.json' or a full path).
    /// </summary>
    [Option("arena-board", Required = false, HelpText = "The path to the board config file (defaults to config/pac-server/boards/board_3_teams.json).")]
    public string? ArenaBoard { get; set; }

    /// <summary>
    /// The ruleset config file name for the arena mode (e.g. 'partie_short_duration.json' or a full path).
    /// </summary>
    [Option("arena-ruleset", Required = false, HelpText = "The path to the ruleset config file (defaults to config/pac-server/games/partie_short_duration.json).")]
    public string? ArenaRuleset { get; set; }

    /// <summary>
    /// The folder path to load heuristic weight JSONs from.
    /// </summary>
    [Option('w', "weights-folder", Required = false, HelpText = "The folder to load heuristic weight profiles from (balanced.json, advantage.json, comeback.json).")]
#if DEBUG
    public string WeightsFolder { get; set; } = "./weights";
#else
    public string WeightsFolder { get; set; } = "/weights";
#endif

    /// <summary>
    /// Validates if all mandatory parameters are set and valid.
    /// </summary>
    /// <param name="errorMessage">Returns a detailed error message if validation fails.</param>
    /// <returns>True if the configuration is valid, otherwise False.</returns>
    public bool Validate(out string errorMessage)
    {
        var missingParams = new List<string>();

        if (string.IsNullOrWhiteSpace(Benchmark) && string.IsNullOrWhiteSpace(Arena))
        {
            if (string.IsNullOrWhiteSpace(ServerUrl))
            {
                missingParams.Add("Server URL (--url, -u, or SERVER_URL Env Var)");
            }
            else if (!Uri.TryCreate(ServerUrl, UriKind.Absolute, out _))
            {
                missingParams.Add("Server URL is not a valid URI (e.g., wss://pac-server.de:443)");
            }
        }

        if (string.IsNullOrWhiteSpace(Name))
            missingParams.Add("AI Name (--name, -n, or NAME Env Var)");

        if (ComplexityFactor < 1 || ComplexityFactor > 10)
            missingParams.Add(
                "Complexity Factor (--complexity, -c, or COMPLEXITY_FACTOR Env Var, valid range: 1-10)"
            );

        if (missingParams.Count > 0)
        {
            errorMessage =
                $"Missing or invalid parameters:\n- {string.Join("\n- ", missingParams)}\n\nUsage: PomomonAI --url <URL> [--name <Name>] [--complexity <1-10>] [--session <Guid>] [--benchmark <scenario>] [--arena <mode>]";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }
}
