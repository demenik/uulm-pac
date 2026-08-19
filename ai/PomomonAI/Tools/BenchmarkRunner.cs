using System.Diagnostics;
using System.Text.Json;
using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tools;

/// <summary>
/// Tool for running isolated MCTS benchmarks with dotnet-trace profiling.
/// </summary>
public static class BenchmarkRunner
{
    /// <summary>
    /// Starts the benchmark for the given scenario, running MCTS and collecting a speedscope profile.
    /// </summary>
    /// <param name="scenario">The name of the scenario to run ('placement', 'movement', 'fighting', or 'all').</param>
    public static async Task RunAsync(string scenario)
    {
        if (scenario.ToLower() == "all")
        {
            await RunSingleScenarioAsync("placement");
            await RunSingleScenarioAsync("movement");
            await RunSingleScenarioAsync("fighting");
        }
        else
        {
            await RunSingleScenarioAsync(scenario);
        }
    }

    private static async Task RunSingleScenarioAsync(string scenario)
    {
        Log.Info($"Starting benchmark for scenario: '{scenario}'...");

        SimGameState state = CreateRealState(
            scenario,
            out MatchConfig matchConfig,
            out BoardConfig boardConfig
        );
        short playerId = state.Player.PlayerId;

        string traceFileName = $"benchmark_{scenario}";
        string speedscopeJsonFile = $"{traceFileName}.speedscope.json";

        if (File.Exists(traceFileName))
            File.Delete(traceFileName);
        if (File.Exists(speedscopeJsonFile))
            File.Delete(speedscopeJsonFile);

        var traceOutput = new System.Text.StringBuilder();
        Process? traceProcess = await StartDotnetTrace(traceFileName, traceOutput);

        if (traceProcess == null)
            return;

        Log.Info("Running MCTS for 1 second...");
        var mctsManager = new MctsSearchManager(timeLimitMs: 1000, seed: 42);
        var (pv, stats) = mctsManager.Search(
            ref state,
            playerId,
            matchConfig,
            boardConfig
        );
        Log.Info($"MCTS finished. Actions in PV: {pv.Count}, First action: {(pv.Count > 0 ? pv[0].Type.ToString() : "None")}");

        StopDotnetTrace(traceProcess);
        PrintFormattedTraceOutput(traceOutput);
        CleanupTraceFiles(traceFileName);

        string fullPath = Path.GetFullPath(speedscopeJsonFile);
        Log.Info($"Trace saved to: {fullPath}");
        Log.Info(
            "Open https://www.speedscope.app and drop the JSON file there to view the profile."
        );
    }

    private static async Task<Process?> StartDotnetTrace(
        string traceFileName,
        System.Text.StringBuilder traceOutput
    )
    {
        var processId = Environment.ProcessId;
        Log.Info($"Attaching dotnet-trace to PID {processId}...");

        var traceProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments =
                    $"trace collect -p {processId} --duration 00:00:00:04 --format speedscope -o {traceFileName}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };

        traceProcess.OutputDataReceived += (s, e) =>
        {
            if (e.Data != null)
                lock (traceOutput)
                    traceOutput.AppendLine(e.Data);
        };
        traceProcess.ErrorDataReceived += (s, e) =>
        {
            if (e.Data != null)
                lock (traceOutput)
                    traceOutput.AppendLine(e.Data);
        };

        try
        {
            traceProcess.Start();
            traceProcess.BeginOutputReadLine();
            traceProcess.BeginErrorReadLine();

            await Task.Delay(1500); // Give dotnet-trace 1.5s to attach properly
            return traceProcess;
        }
        catch (Exception ex)
        {
            Log.Error($"Failed to start dotnet-trace: {ex.Message}. Make sure it is installed.");
            return null;
        }
    }

    private static void StopDotnetTrace(Process traceProcess)
    {
        Log.Info("Waiting for dotnet-trace to finalize profile...");
        try
        {
            traceProcess.WaitForExit(15000); // Give it up to 15 seconds to convert the trace
        }
        catch { }
    }

    private static void PrintFormattedTraceOutput(System.Text.StringBuilder traceOutput)
    {
        string outputStr;
        lock (traceOutput)
            outputStr = traceOutput.ToString().Trim();

        string[] lines = outputStr.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        int maxLength = 0;
        foreach (var line in lines)
            if (line.Length > maxLength)
                maxLength = line.Length;

        string title = " dotnet trace output ";
        if (maxLength < title.Length + 4)
            maxLength = title.Length + 4;

        int leftDashes = (maxLength - title.Length) / 2;
        int rightDashes = maxLength - title.Length - leftDashes;

        string header = new string('-', leftDashes) + title + new string('-', rightDashes);
        string footer = new string('-', maxLength);

        Log.Info("\n" + header);
        Console.WriteLine(outputStr);
        Log.Info(footer + "\n");
    }

    private static void CleanupTraceFiles(string traceFileName)
    {
        if (File.Exists(traceFileName))
            File.Delete(traceFileName);
    }

    private static string FindProjectRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir, "config")))
                return dir;
            dir = Path.GetDirectoryName(dir);
        }
        return Directory.GetCurrentDirectory();
    }

    private static SimGameState CreateRealState(
        string scenario,
        out MatchConfig matchConfig,
        out BoardConfig boardConfig
    )
    {
        string root = FindProjectRoot();
        string matchConfigPath = Path.Combine(root, "config", "pac-server", "games", "partie_short_duration.json");
        string boardConfigPath = Path.Combine(root, "config", "pac-server", "boards", "board_3_teams.json");

        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        matchConfig =
            JsonSerializer.Deserialize<MatchConfig>(File.ReadAllText(matchConfigPath), jsonOptions)
            ?? MatchConfig.Default;
        boardConfig =
            JsonSerializer.Deserialize<BoardConfig>(File.ReadAllText(boardConfigPath), jsonOptions)
            ?? BoardConfig.Default;

        SimGameState state = ArenaRunner.CreateStateFromConfig(matchConfig, boardConfig);

        short player1 = 1;
        short player2 = 2;
        short player3 = 3;

        var tiles = boardConfig.Tiles;
        var arenaTile = tiles.FirstOrDefault(t => t.Type == TileType.ARENA) ?? tiles[0];
        var farmTile = tiles.FirstOrDefault(t => t.Type == TileType.BERRYFARM) ?? tiles[0];
        var normalTile = tiles.FirstOrDefault(t => t.Type == TileType.NORMAL) ?? tiles[0];

        int pomId = 1;
        state.PomCount = 0;

        if (scenario.ToLower() == "fighting")
        {
            // All on arena to force massive fighting permutations
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player1, Type = PomType.FIRE, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player1, Type = PomType.WATER, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player2, Type = PomType.PLANT, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player2, Type = PomType.WATER, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player3, Type = PomType.PLANT, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player3, Type = PomType.FIRE, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
        }
        else
        {
            // Spread out to force many movement/placement permutations
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player1, Type = PomType.FIRE, X = normalTile.X, Y = normalTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player1, Type = PomType.WATER, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player2, Type = PomType.PLANT, X = normalTile.X, Y = normalTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player2, Type = PomType.WATER, X = farmTile.X, Y = farmTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player3, Type = PomType.PLANT, X = arenaTile.X, Y = arenaTile.Y, Fed = true };
            state.Poms[state.PomCount++] = new SimPom { PomId = (short)pomId++, OwnerId = player3, Type = PomType.FIRE, X = farmTile.X, Y = farmTile.Y, Fed = true };
        }

        switch (scenario.ToLower())
        {
            case "placement":
                state.CurrentPhase = PhaseType.PLACEMENT_PHASE;
                break;
            case "movement":
                state.CurrentPhase = PhaseType.MOVEMENT_PHASE;
                break;
            case "fighting":
                state.CurrentPhase = PhaseType.FIGHT_PHASE;
                break;
            default:
                throw new ArgumentException($"Invalid scenario '{scenario}'.");
        }

        return state;
    }
}
