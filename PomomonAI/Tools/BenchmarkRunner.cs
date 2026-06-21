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
    /// <param name="scenario">The name of the scenario to run (e.g. 'simple', 'difficult').</param>
    public static async Task RunAsync(string scenario)
    {
        Log.Info($"Starting benchmark for scenario: '{scenario}'...");

        SimGameState state = CreateDummyState(scenario);
        Guid playerId = state.Player.PlayerId;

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
                traceOutput.AppendLine(e.Data);
        };
        traceProcess.ErrorDataReceived += (s, e) =>
        {
            if (e.Data != null)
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
        string outputStr = traceOutput.ToString().Trim();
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
        Guid player1 = Guid.NewGuid();
        Guid player2 = Guid.NewGuid();

        SimPlayer[] enemies = new SimPlayer[1];
        enemies[0] = new SimPlayer { PlayerId = player2, OwnedBerries = 10 };

        SimPom[] poms = new SimPom[10];
        SimTerritory[] territories = new SimTerritory[5];

        var state = new SimGameState(enemies, poms, territories)
        {
            EnemyCount = 1,
            PomCount = 0,
            TerritoryCount = 0,
            Player = new SimPlayer { PlayerId = player1, OwnedBerries = 10 },
            CurrentPhase = PhaseType.SUPPLY_PHASE,
        };

        state.Poms[0] = new SimPom
        {
            PomId = Guid.NewGuid(),
            OwnerId = player1,
            Type = PomType.FIRE,
            X = 1,
            Y = 1,
            Fed = true,
        };
        state.Poms[1] = new SimPom
        {
            PomId = Guid.NewGuid(),
            OwnerId = player2,
            Type = PomType.PLANT,
            X = 1,
            Y = 1,
            Fed = true,
        };
        state.PomCount = 2;

        switch (scenario)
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
                    $"Invalid scenario '{scenario}'. Please use either 'placement', 'movement' or 'fighting'."
                );
        }

        return state;
    }
}
