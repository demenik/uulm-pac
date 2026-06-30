using PomomonShared.Models;

namespace PomomonAI.Tools;

public static partial class ArenaRunner
{
    private static void RunBaseline(MatchConfig matchConfig, BoardConfig boardConfig)
    {
        Log.Info($"Starting Baseline Arena: MCTS (Complexity 10) vs MCTS (Baseline) vs Random AIs");
        int matches = 5;
        int mctsWins = 0;
        int totalRounds = 0;
        int totalBerryDiff = 0;
        int totalPomDiff = 0;

        var matchResults = new List<string[]>();

        Log.StartProgress(matches, "Baseline Matches");

        for (int i = 0; i < matches; i++)
        {
            var result = PlayMatch(
                useMctsForPlayer1: true,
                timeLimitMs: 200,
                matchConfig,
                boardConfig
            );

            if (result.Winner == 1)
                mctsWins++;
            totalRounds += result.Rounds - 1;
            totalBerryDiff += result.P1Berries - result.P2Berries;
            totalPomDiff += result.P1Poms - result.P2Poms;

            string winnerName =
                result.Winner == 1
                    ? "MCTS"
                    : (result.Winner == 2 ? "Baseline" : $"Random (P{result.Winner})");

            matchResults.Add(
                new string[]
                {
                    (i + 1).ToString(),
                    winnerName,
                    result.WinReason.ToString(),
                    (result.Rounds - 1).ToString(),
                    $"{result.P1Berries} / {result.P2Berries}",
                    $"{result.P1Poms} / {result.P2Poms}",
                }
            );

            Log.TotalProgress++;
        }

        Log.ClearProgress();

        Log.Info(
            Log.Table(
                "MATCH RESULTS",
                new string[]
                {
                    "Match",
                    "Winner",
                    "Reason",
                    "Rounds",
                    "Berries (P1/P2)",
                    "Poms (P1/P2)",
                },
                matchResults.ToArray()
            )
        );

        double winrate = (double)mctsWins / matches;
        double avgRounds = (double)totalRounds / matches;
        double avgBerryDiff = (double)totalBerryDiff / matches;
        double avgPomDiff = (double)totalPomDiff / matches;

        double sanityScore =
            (winrate * 10000) + (1000.0 / Math.Max(1, avgRounds)) + avgBerryDiff + avgPomDiff;

        Log.Info(
            Log.Table(
                "BASELINE ARENA RESULTS",
                new string[]
                {
                    "Win Rate (MCTS)",
                    "Avg Rounds to Win",
                    "Avg Berry Diff",
                    "Avg Pom Diff",
                    "SANITY SCORE",
                },
                new string[][]
                {
                    new string[]
                    {
                        winrate.ToString("P"),
                        avgRounds.ToString("F1"),
                        avgBerryDiff.ToString("F1"),
                        avgPomDiff.ToString("F1"),
                        sanityScore.ToString("F1"),
                    },
                }
            )
        );
    }
}
