using PomomonAI.Configuration;
using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tools;

/// <summary>
/// Tool for running local AI matches without network connections.
/// </summary>
public static class ArenaRunner
{
    /// <summary>
    /// Executes the arena mode based on the configuration.
    /// </summary>
    /// <param name="config">The AI configuration object.</param>
    public static async Task RunAsync(AIConfig config)
    {
        string mode = config.Arena?.ToLower() ?? "baseline";
        string opponent = config.ArenaOpponent?.ToLower() ?? "random";
        bool useMctsOpponent = opponent == "mcts";

        if (mode == "weights")
            RunEvolution(useMctsOpponent);
        else
            RunBaseline(useMctsOpponent);

        await Task.CompletedTask;
    }

    private static void RunBaseline(bool useMctsOpponent)
    {
        Log.Info($"Starting Baseline Arena: MCTS (Complexity 10) vs {(useMctsOpponent ? "MCTS (Baseline)" : "Random AI")}");
        int matches = 5;
        int mctsWins = 0;
        int totalRounds = 0;
        int totalBerryDiff = 0;
        int totalPomDiff = 0;

        for (int i = 0; i < matches; i++)
        {
            Log.Info($"Match {i + 1}/{matches} is starting...");
            var result = PlayMatch(
                useMctsForPlayer1: true,
                useMctsForPlayer2: useMctsOpponent,
                timeLimitMs: 200
            );

            if (result.Winner == 1) mctsWins++;
            totalRounds += result.Rounds - 1;
            totalBerryDiff += result.P1Berries - result.P2Berries;
            totalPomDiff += result.P1Poms - result.P2Poms;
            Log.Info($"Match {i + 1} finished. Winner: {(result.Winner == 1 ? "MCTS" : "Random")}, Rounds: {result.Rounds}");
        }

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

    private static void RunEvolution(bool useMctsOpponent)
    {
        Log.Info($"Starting Evolutionary Optimization for Heuristic Weights against {(useMctsOpponent ? "MCTS" : "Random AI")}...");
        int popSize = 10;
        int generations = 5;
        Random rnd = new Random(42);

        // Individual: [wArenas, wTiles, wFarms, wPoms, wBerries, wDist, wTerrain, wTypeAdv]
        List<double[]> population = new List<double[]>();
        for (int i = 0; i < popSize; i++)
        {
            population.Add(new double[] {
                rnd.NextDouble() * 200, // wArenas
                rnd.NextDouble() * 50,  // wTiles
                rnd.NextDouble() * 100, // wFarms
                rnd.NextDouble() * 100, // wPoms
                rnd.NextDouble() * 10,  // wBerries
                rnd.NextDouble() * 50,  // wDist
                rnd.NextDouble() * 50,  // wTerrain
                rnd.NextDouble() * 20   // wTypeAdv
            });
        }

        for (int gen = 0; gen < generations; gen++)
        {
            Log.Info($"--- Generation {gen + 1}/{generations} ---");
            var scoredPop = new List<(double[] weights, double score)>();

            foreach (var ind in population)
            {
                ApplyWeights(ind);
                // play 2 matches against Random AI
                int wins = 0;
                int berryDiff = 0;
                int matches = 2;
                for (int m = 0; m < matches; m++)
                {
                    var result = PlayMatch(
                        useMctsForPlayer1: true,
                        useMctsForPlayer2: useMctsOpponent,
                        timeLimitMs: 50
                    ); // Fast MCTS

                    if (result.Winner == 1)
                        wins++;

                    berryDiff += (result.P1Berries - result.P2Berries);
                }
                double score = (wins * 1000) + berryDiff;
                scoredPop.Add((ind, score));
            }

            scoredPop = scoredPop.OrderByDescending(x => x.score).ToList();
            Log.Info($"Best Score in Gen {gen + 1}: {scoredPop[0].score}");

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
                        if (child[j] < 0) child[j] = 0;
                    }
                }
                nextPop.Add(child);
            }
            population = nextPop;
        }

        ApplyWeights(population[0]); // Best weights

        Log.Info(
            Log.Table(
                "EVOLUTION FINISHED - BEST WEIGHTS",
                new string[]
                {
                    "wArenas",
                    "wTiles",
                    "wFarms",
                    "wPoms",
                    "wBerries",
                    "wDist",
                    "wTerrain",
                    "wTypeAdv",
                },
                new string[][]
                {
                    new string[]
                    {
                        population[0][0].ToString("F1"),
                        population[0][1].ToString("F1"),
                        population[0][2].ToString("F1"),
                        population[0][3].ToString("F1"),
                        population[0][4].ToString("F1"),
                        population[0][5].ToString("F1"),
                        population[0][6].ToString("F1"),
                        population[0][7].ToString("F1"),
                    },
                }
            )
        );
    }

    private static void ApplyWeights(double[] w)
    {
        SimGameState.wArenas = w[0];
        SimGameState.wTiles = w[1];
        SimGameState.wFarms = w[2];
        SimGameState.wPoms = w[3];
        SimGameState.wBerries = w[4];
        SimGameState.wDist = w[5];
        SimGameState.wTerrain = w[6];
        SimGameState.wTypeAdv = w[7];
    }

    private static (
        int Winner,
        int Rounds,
        int P1Berries,
        int P2Berries,
        int P1Poms,
        int P2Poms
    ) PlayMatch(bool useMctsForPlayer1, bool useMctsForPlayer2, int timeLimitMs)
    {
        var state = CreateBalancedState();
        Guid p1Id = state.Player.PlayerId;
        Guid p2Id = state.Enemies[0].PlayerId;

        var mcts1 = new MctsSearchManager(timeLimitMs, seed: Environment.TickCount);
        var mcts2 = new MctsSearchManager(timeLimitMs, seed: Environment.TickCount + 1);
        var rnd = new Random();

        int maxRounds = 30;
        int winner = 0;

        while (state.CurrentRound <= maxRounds)
        {
            if (CheckGameOver(ref state, p1Id, p2Id, out winner)) break;

            TakeActions(ref state, p1Id, useMctsForPlayer1 ? mcts1 : null, rnd);
            TakeActions(ref state, p2Id, useMctsForPlayer2 ? mcts2 : null, rnd);

            state.AdvancePhase(MatchConfig.Default, rnd);
        }

        if (winner == 0)
        {
            winner = DetermineWinnerByTiebreakers(ref state, p1Id, p2Id);
        }

        int p1Poms = 0, p2Poms = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == p1Id) p1Poms++;
            else if (state.Poms[i].OwnerId == p2Id) p2Poms++;
        }

        return (
            winner,
            state.CurrentRound,
            state.Player.OwnedBerries,
            state.Enemies[0].OwnedBerries,
            p1Poms,
            p2Poms
        );
    }

    internal static int DetermineWinnerByTiebreakers(ref SimGameState state, Guid p1Id, Guid p2Id)
    {
        int p1Arenas = 0, p2Arenas = 0;
        int p1Territories = 0, p2Territories = 0;

        for (int i = 0; i < state.TerritoryCount; i++)
        {
            if (state.Territories[i].OwnerId == p1Id)
            {
                p1Territories++;
                if (state.Territories[i].TileType == TileType.ARENA) p1Arenas++;
            }
            else if (state.Territories[i].OwnerId == p2Id)
            {
                p2Territories++;
                if (state.Territories[i].TileType == TileType.ARENA) p2Arenas++;
            }
        }

        if (p1Arenas != p2Arenas)
            return p1Arenas > p2Arenas ? 1 : 2;
        if (p1Territories != p2Territories)
            return p1Territories > p2Territories ? 1 : 2;

        int p1Poms = 0, p2Poms = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == p1Id)
                p1Poms++;
            else if (state.Poms[i].OwnerId == p2Id)
                p2Poms++;
        }

        if (p1Poms != p2Poms)
            return p1Poms > p2Poms ? 1 : 2;

        int p1Berries = 0, p2Berries = 0;
        if (state.Player.PlayerId == p1Id)
        {
            p1Berries = state.Player.OwnedBerries;
            p2Berries = state.Enemies[0].OwnedBerries;
        }
        else
        {
            p2Berries = state.Player.OwnedBerries;
            p1Berries = state.Enemies[0].OwnedBerries;
        }

        if (p1Berries != p2Berries) return p1Berries > p2Berries ? 1 : 2;

        return 1; // tiebreaker
    }

    private static void TakeActions(ref SimGameState state, Guid playerId, MctsSearchManager? mcts, Random rnd)
    {
        int maxActions = 3;
        bool swapped = false;

        // Swap players since ComputeValue always evals from the perspective of state.Player
        if (state.Player.PlayerId != playerId && state.EnemyCount > 0)
        {
            for (int i = 0; i < state.EnemyCount; i++)
            {
                if (state.Enemies[i].PlayerId == playerId)
                {
                    var temp = state.Player;
                    state.Player = state.Enemies[i];
                    state.Enemies[i] = temp;
                    swapped = true;
                    break;
                }
            }
        }

        for (int i = 0; i < maxActions; i++)
        {
            MCTS.Action chosenAction = default;
            if (mcts != null)
            {
                var (pv, _) = mcts.Search(ref state, playerId, MatchConfig.Default, BoardConfig.Default);

                if (pv.Count > 0)
                    chosenAction = pv[0];
                else
                    break;
            }
            else
            {
                if (
                    !TryGetRandomActionForPhase(
                        ref state,
                        playerId,
                        MatchConfig.Default,
                        BoardConfig.Default,
                        rnd,
                        out chosenAction
                    )
                )
                    break;
            }

            state.ApplyAction(playerId, ref chosenAction, MatchConfig.Default, rnd);
        }

        if (swapped)
        {
            for (int i = 0; i < state.EnemyCount; i++)
            {
                if (state.Player.PlayerId == playerId && state.Enemies[i].PlayerId != playerId)
                {
                    var temp = state.Player;
                    state.Player = state.Enemies[i];
                    state.Enemies[i] = temp;
                    break;
                }
            }
        }
    }

    private static bool TryGetRandomActionForPhase(
        ref SimGameState state,
        Guid pId,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        return state.CurrentPhase switch
        {
            PhaseType.PLACEMENT_PHASE => state.TryGetRandomPlacementAction(
                pId,
                matchConfig,
                random,
                out action
            ),
            PhaseType.MOVEMENT_PHASE => state.TryGetRandomMovementAction(
                pId,
                matchConfig,
                boardConfig,
                random,
                out action
            ),
            PhaseType.FIGHT_PHASE => state.TryGetRandomFightAction(pId, random, out action),
            _ => false,
        };
    }

    internal static bool CheckGameOver(ref SimGameState state, Guid p1Id, Guid p2Id, out int winner)
    {
        winner = 0;
        int p1Arenas = 0, p2Arenas = 0;
        for (int i = 0; i < state.TerritoryCount; i++)
        {
            if (state.Territories[i].TileType == TileType.ARENA)
            {
                if (state.Territories[i].OwnerId == p1Id) p1Arenas++;
                else if (state.Territories[i].OwnerId == p2Id) p2Arenas++;
            }
        }
        if (SimGameState.TotalArenas > 0)
        {
            if (p1Arenas == SimGameState.TotalArenas)
            {
                winner = 1;
                return true;
            }
            if (p2Arenas == SimGameState.TotalArenas)
            {
                winner = 2;
                return true;
            }
        }

        bool p1Alive = state.Player.OwnedBerries > 0;
        bool p2Alive = state.Enemies[0].OwnedBerries > 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == p1Id)
                p1Alive = true;
            if (state.Poms[i].OwnerId == p2Id)
                p2Alive = true;
        }
        for (int i = 0; i < state.TerritoryCount; i++)
        {
            if (state.Territories[i].OwnerId == p1Id)
                p1Alive = true;
            if (state.Territories[i].OwnerId == p2Id)
                p2Alive = true;
        }

        if (!p1Alive)
        {
            winner = 2;
            return true;
        }
        if (!p2Alive)
        {
            winner = 1;
            return true;
        }

        return false;
    }

    internal static SimGameState CreateBalancedState()
    {
        Guid player1 = Guid.NewGuid();
        Guid player2 = Guid.NewGuid();

        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.DistToArenaMap.Clear();
        SimGameState.NeighborMap.Clear();
        SimGameState.TotalArenas = 2;

        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                var type = (x == 2 && y == 0) || (x == 2 && y == 4) ? TileType.ARENA : ((x + y) % 3 == 0 ? TileType.BERRYFARM : TileType.NORMAL);
                var terrain = (x + y) % 2 == 0 ? TerrainType.SAVANNA : TerrainType.GLACIER;
                SimGameState.TileTypeMap[(x, y)] = type;
                SimGameState.TerrainTypeMap[(x, y)] = terrain;

                int d1 = Math.Abs(x - 2) + Math.Abs(y - 0);
                int d2 = Math.Abs(x - 2) + Math.Abs(y - 4);
                SimGameState.DistToArenaMap[(x, y)] = Math.Min(d1, d2);
            }
        }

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
            CurrentRound = 1,
            CostWater = 2,
            CostPlant = 3,
            CostFire = 4
        };

        state.Territories[0] = new SimTerritory { X = 2, Y = 0, TileType = TileType.ARENA, OwnerId = player1 };
        state.Territories[1] = new SimTerritory { X = 2, Y = 4, TileType = TileType.ARENA, OwnerId = player2 };
        state.Territories[2] = new SimTerritory { X = 1, Y = 1, TileType = TileType.BERRYFARM, OwnerId = player1 };
        state.Territories[3] = new SimTerritory { X = 3, Y = 3, TileType = TileType.BERRYFARM, OwnerId = player2 };
        state.TerritoryCount = 4;

        return state;
    }
}
