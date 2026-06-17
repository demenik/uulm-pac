using System.Diagnostics;
using System.Runtime.InteropServices;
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
        MatchConfig matchConfig = MatchConfig.Default;
        BoardConfig boardConfig = BoardConfig.Default;

        string traceFileName = $"benchmark_{scenario}";
        string rawNettraceFile = $"{traceFileName}.nettrace";
        string speedscopeJsonFile = $"{traceFileName}.speedscope.json";

        var processId = Environment.ProcessId;
        Log.Info($"Attaching dotnet-trace to PID {processId}...");

        var traceProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"trace collect -p {processId} --format speedscope -o {traceFileName}",
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };

        try
        {
            traceProcess.Start();
            // Wait for dotnet-trace to attach
            await Task.Delay(1000);
        }
        catch (Exception ex)
        {
            Log.Error(
                $"Failed to start dotnet-trace: {ex.Message}. Make sure it is installed (dotnet tool install -g dotnet-trace)."
            );
            return;
        }

        Log.Info("Running MCTS for 1 second...");
        var mctsManager = new MctsSearchManager(timeLimitMs: 1000);

        MCTS.Action bestAction = mctsManager.Search(ref state, playerId, matchConfig, boardConfig);

        Log.Info($"MCTS finished. Best action: {bestAction.Type}");

        Log.Info("Stopping dotnet-trace...");
        try
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                Process.Start("kill", $"-SIGINT {traceProcess.Id}")?.WaitForExit();
            else
                traceProcess.Kill();

            traceProcess.WaitForExit(3000);
        }
        catch { }

        if (File.Exists(rawNettraceFile))
        {
            File.Delete(rawNettraceFile);
        }

        string fullPath = Path.GetFullPath(speedscopeJsonFile);
        Log.Info($"Trace saved to: {fullPath}");
        Log.Info(
            "Open https://www.speedscope.app and drop the JSON file there to view the profile."
        );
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
                    $"Invalid scenario '{scenario}'. Please use eithjer 'placement', 'movement' or 'fighting'."
                );
        }

        return state;
    }
}
