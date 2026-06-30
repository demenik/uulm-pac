using System.Diagnostics;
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

        SimGameState state = CreateDummyState(scenario);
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
            MatchConfig.Default,
            BoardConfig.Default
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

    private static SimGameState CreateDummyState(string scenario)
    {
        short player1 = 1;
        short player2 = 2;

        // 1. Setup Static Maps (Global Board)
        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.DistToArenaMap.Clear();
        SimGameState.NeighborMap.Clear();
        SimGameState.TerritoryIndexMap.Clear();
        SimGameState.TotalArenas = 2;
        SimGameState.ArenaIndices = new[] { 0, 1 };

        // Create a 5x5 grid
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                var type = (x == 2 && y == 2) || (x == 0 && y == 4) ? TileType.ARENA : ((x + y) % 3 == 0 ? TileType.BERRYFARM : TileType.NORMAL);
                var terrain = (x + y) % 2 == 0 ? TerrainType.SAVANNA : TerrainType.GLACIER;
                SimGameState.TileTypeMap[(x, y)] = type;
                SimGameState.TerrainTypeMap[(x, y)] = terrain;

                // Simple Manhattan distance to nearest arena
                int d1 = Math.Abs(x - 2) + Math.Abs(y - 2);
                int d2 = Math.Abs(x - 0) + Math.Abs(y - 4);
                SimGameState.DistToArenaMap[(x, y)] = Math.Min(d1, d2);
            }
        }

        // Neighbors
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                var neighbors = new List<(int, int)>();
                if (x > 0) neighbors.Add((x - 1, y));
                if (x < 4) neighbors.Add((x + 1, y));
                if (y > 0) neighbors.Add((x, y - 1));
                if (y < 4) neighbors.Add((x, y + 1));
                SimGameState.NeighborMap[(x, y)] = neighbors.ToArray();
            }
        }

        // 2. Setup Players and State
        SimPlayer[] enemies = new SimPlayer[1];
        enemies[0] = new SimPlayer { PlayerId = player2, OwnedBerries = 50 };

        SimPom[] poms = new SimPom[100];
        SimTerritory[] territories = new SimTerritory[50];

        var state = new SimGameState(enemies, poms, territories)
        {
            EnemyCount = 1,
            PomCount = 0,
            TerritoryCount = 0,
            Player = new SimPlayer { PlayerId = player1, OwnedBerries = 50 },
            CurrentPhase = PhaseType.SUPPLY_PHASE,
        };

        // 3. Add Territories
        state.Territories[0] = new SimTerritory { X = 2, Y = 2, TileType = TileType.ARENA, OwnerId = player1 };
        SimGameState.TerritoryIndexMap[(2, 2)] = 0;
        state.Territories[1] = new SimTerritory { X = 0, Y = 4, TileType = TileType.ARENA, OwnerId = player2 };
        SimGameState.TerritoryIndexMap[(0, 4)] = 1;
        state.Territories[2] = new SimTerritory { X = 1, Y = 1, TileType = TileType.BERRYFARM, OwnerId = player1 };
        SimGameState.TerritoryIndexMap[(1, 1)] = 2;
        state.Territories[3] = new SimTerritory { X = 3, Y = 3, TileType = TileType.BERRYFARM, OwnerId = player2 };
        SimGameState.TerritoryIndexMap[(3, 3)] = 3;
        state.TerritoryCount = 4;

        // 4. Add Poms
        state.Poms[0] = new SimPom { PomId = 1, OwnerId = player1, Type = PomType.FIRE, X = 1, Y = 1, Fed = true };
        state.Poms[1] = new SimPom { PomId = 2, OwnerId = player1, Type = PomType.FIRE, X = 2, Y = 1, Fed = true };
        state.Poms[2] = new SimPom { PomId = 3, OwnerId = player1, Type = PomType.WATER, X = 2, Y = 2, Fed = true };

        state.Poms[3] = new SimPom { PomId = 4, OwnerId = player2, Type = PomType.PLANT, X = 3, Y = 3, Fed = true };
        state.Poms[4] = new SimPom { PomId = 5, OwnerId = player2, Type = PomType.WATER, X = 0, Y = 4, Fed = true };
        state.Poms[5] = new SimPom { PomId = 6, OwnerId = player2, Type = PomType.PLANT, X = 4, Y = 3, Fed = true };
        state.PomCount = 6;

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
                throw new ArgumentException(
                    $"Invalid scenario '{scenario}'. Please use 'placement', 'movement', 'fighting' or 'all'."
                );
        }

        return state;
    }
}
