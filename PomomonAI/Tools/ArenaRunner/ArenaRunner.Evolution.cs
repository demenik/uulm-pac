using PomomonAI.Configuration;
using PomomonShared.Models;

namespace PomomonAI.Tools;

public static partial class ArenaRunner
{
    private static void RunEvolution(MatchConfig matchConfig, BoardConfig boardConfig)
    {
        Log.Info(
            $"Starting Evolutionary Optimization for Heuristic Weights against MCTS and Random AIs..."
        );
        int popSize = 10;
        int generations = 5;
        Random rnd = new Random(42);

        // Individual: [wArenas, wTiles, wFarms, wPoms, wStarvation, wDist, wTerrain, wTypeAdv]
        List<double[]> population = new List<double[]>();
        for (int i = 0; i < popSize; i++)
        {
            population.Add(
                new double[]
                {
                    rnd.NextDouble() * 200, // wArenas
                    rnd.NextDouble() * 50, // wTiles
                    rnd.NextDouble() * 100, // wFarms
                    rnd.NextDouble() * 100, // wPoms
                    rnd.NextDouble() * 100, // wStarvation
                    rnd.NextDouble() * 50, // wDist
                    rnd.NextDouble() * 50, // wTerrain
                    rnd.NextDouble() * 20, // wTypeAdv
                }
            );
        }

        var generationResults = new List<string[]>();
        double previousBestScore = 0;

        Log.StartProgress(generations * popSize * 2, "Evolution");

        for (int gen = 0; gen < generations; gen++)
        {
            var scoredPop = new List<(double[] weights, double score)>();

            foreach (var ind in population)
            {
                var weights = ApplyWeights(ind);
                // play 2 matches against Random AI
                int wins = 0;
                int berryDiff = 0;
                int matches = 2;
                for (int m = 0; m < matches; m++)
                {
                    var result = PlayMatch(
                        useMctsForPlayer1: true,
                        timeLimitMs: 50,
                        matchConfig,
                        boardConfig,
                        weights
                    ); // Fast MCTS

                    if (result.Winner == 1)
                        wins++;

                    berryDiff += (result.P1Berries - result.P2Berries);
                    Log.TotalProgress++;
                }
                double score = (wins * 1000) + berryDiff;
                scoredPop.Add((ind, score));
            }

            scoredPop = scoredPop.OrderByDescending(x => x.score).ToList();

            double improvement = 0;
            if (gen > 0 && previousBestScore != 0)
                improvement =
                    ((scoredPop[0].score - previousBestScore) / Math.Abs(previousBestScore)) * 100;
            previousBestScore = scoredPop[0].score;

            var bestW = scoredPop[0].weights;
            string impStr =
                gen == 0 ? "-" : (improvement >= 0 ? $"+{improvement:F1}%" : $"{improvement:F1}%");

            generationResults.Add(
                new string[]
                {
                    (gen + 1).ToString(),
                    scoredPop[0].score.ToString("F1"),
                    impStr,
                    bestW[0].ToString("F1"),
                    bestW[1].ToString("F1"),
                    bestW[2].ToString("F1"),
                    bestW[3].ToString("F1"),
                    bestW[4].ToString("F1"),
                    bestW[5].ToString("F1"),
                    bestW[6].ToString("F1"),
                    bestW[7].ToString("F1"),
                }
            );

            // Select top half, breed, mutate
            var nextPop = new List<double[]>();
            int elites = popSize / 2;
            for (int i = 0; i < elites; i++)
                nextPop.Add((double[])scoredPop[i].weights.Clone()); // Keep elites

            for (int i = elites; i < popSize; i++)
            {
                var parent1 = scoredPop[rnd.Next(elites)].weights;
                var parent2 = scoredPop[rnd.Next(elites)].weights;
                var child = new double[8];
                for (int j = 0; j < 8; j++)
                {
                    child[j] = rnd.NextDouble() > 0.5 ? parent1[j] : parent2[j];
                    if (rnd.NextDouble() < 0.2) // 20% mutation
                    {
                        child[j] += (rnd.NextDouble() - 0.5) * 20;
                        if (child[j] < 0)
                            child[j] = 0;
                    }
                }
                nextPop.Add(child);
            }
            population = nextPop;
        }

        Log.ClearProgress();

        ApplyWeights(population[0]); // Best weights

        Log.Info(
            Log.Table(
                "EVOLUTION GENERATIONS",
                new string[]
                {
                    "Gen",
                    "Best Score",
                    "Improv",
                    "wArenas",
                    "wTiles",
                    "wFarms",
                    "wPoms",
                    "wStarv",
                    "wDist",
                    "wTerr",
                    "wTypeAdv",
                },
                generationResults.ToArray()
            )
        );
    }

    private static HeuristicWeights ApplyWeights(double[] w) =>
        new HeuristicWeights
        {
            Arenas = w[0],
            Tiles = w[1],
            Farms = w[2],
            Poms = w[3],
            Starvation = w[4],
            Dist = w[5],
            Terrain = w[6],
            TypeAdv = w[7],
        };
}
