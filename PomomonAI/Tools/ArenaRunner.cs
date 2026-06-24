using System.Text.Json;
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

            if (result.Winner == 1) mctsWins++;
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
                new string[] { "Match", "Winner", "Reason", "Rounds", "Berries (P1/P2)", "Poms (P1/P2)" },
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

    private static void RunEvolution(MatchConfig matchConfig, BoardConfig boardConfig)
    {
        Log.Info($"Starting Evolutionary Optimization for Heuristic Weights against MCTS and Random AIs...");
        int popSize = 10;
        int generations = 5;
        Random rnd = new Random(42);

        // Individual: [wArenas, wTiles, wFarms, wPoms, wStarvation, wDist, wTerrain, wTypeAdv]
        List<double[]> population = new List<double[]>();
        for (int i = 0; i < popSize; i++)
        {
            population.Add(new double[] {
                rnd.NextDouble() * 200, // wArenas
                rnd.NextDouble() * 50,  // wTiles
                rnd.NextDouble() * 100, // wFarms
                rnd.NextDouble() * 100, // wPoms
                rnd.NextDouble() * 100, // wStarvation
                rnd.NextDouble() * 50,  // wDist
                rnd.NextDouble() * 50,  // wTerrain
                rnd.NextDouble() * 20   // wTypeAdv
            });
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
            string impStr = gen == 0 ? "-" : (improvement >= 0 ? $"+{improvement:F1}%" : $"{improvement:F1}%");

            generationResults.Add(new string[] {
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
                bestW[7].ToString("F1")
            });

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

        Log.ClearProgress();

        ApplyWeights(population[0]); // Best weights

        Log.Info(
            Log.Table(
                "EVOLUTION GENERATIONS",
                new string[]
                {
                    "Gen", "Best Score", "Improv",
                    "wArenas", "wTiles", "wFarms", "wPoms",
                    "wStarv", "wDist", "wTerr", "wTypeAdv"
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

    private static (
        int Winner,
        WinReason WinReason,
        int Rounds,
        int P1Berries,
        int P2Berries,
        int P1Poms,
        int P2Poms
    ) PlayMatch(
        bool useMctsForPlayer1,
        int timeLimitMs,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        HeuristicWeights? p1Weights = null
    )
    {
        var state = CreateStateFromConfig(matchConfig, boardConfig);
        short p1Id = state.Player.PlayerId;
        short p2Id = state.Enemies[0].PlayerId;

        var mcts1 = new MctsSearchManager(timeLimitMs, seed: Environment.TickCount, weights: p1Weights);
        var mcts2 = new MctsSearchManager(timeLimitMs, seed: Environment.TickCount + 1);
        var rnd = new Random();

        int maxRounds = matchConfig.Match.MaxRounds;
        int winner = 0;
        WinReason winReason = WinReason.RANDOM_ALGO;

        while (state.CurrentRound <= maxRounds)
        {
            Log.RenderDoubleProgressBar(state.CurrentRound, maxRounds);

            if (CheckGameOver(ref state, out winner, out winReason)) break;

            TakeActions(ref state, p1Id, useMctsForPlayer1 ? mcts1 : null, rnd, matchConfig, boardConfig);
            TakeActions(ref state, p2Id, mcts2, rnd, matchConfig, boardConfig);

            for (int i = 1; i < state.EnemyCount; i++)
                TakeActions(ref state, state.Enemies[i].PlayerId, null, rnd, matchConfig, boardConfig);

            state.AdvancePhase(matchConfig, rnd);
        }

        if (winner == 0)
        {
            var tb = DetermineWinnerByTiebreakers(ref state);
            winner = tb.Winner;
            winReason = tb.Reason;
        }

        int p1Poms = 0, p2Poms = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == p1Id) p1Poms++;
            else if (state.Poms[i].OwnerId == p2Id) p2Poms++;
        }

        return (
            winner,
            winReason,
            state.CurrentRound,
            state.Player.OwnedBerries,
            state.Enemies[0].OwnedBerries,
            p1Poms,
            p2Poms
        );
    }

    internal static (int Winner, WinReason Reason) DetermineWinnerByTiebreakers(ref SimGameState state)
    {
        var playerIds = new List<short> { state.Player.PlayerId };
        for (int i = 0; i < state.EnemyCount; i++)
            playerIds.Add(state.Enemies[i].PlayerId);

        var arenas = new Dictionary<short, int>();
        var territories = new Dictionary<short, int>();
        var poms = new Dictionary<short, int>();
        var berries = new Dictionary<short, int>();

        foreach (var p in playerIds)
        {
            arenas[p] = 0;
            territories[p] = 0;
            poms[p] = 0;
            berries[p] = 0;
        }

        for (int i = 0; i < state.TerritoryCount; i++)
        {
            var owner = state.Territories[i].OwnerId;
            if (owner != -1 && playerIds.Contains(owner))
            {
                territories[owner]++;
                if (state.Territories[i].TileType == TileType.ARENA)
                    arenas[owner]++;
            }
        }

        for (int i = 0; i < state.PomCount; i++)
        {
            var owner = state.Poms[i].OwnerId;
            if (owner != -1 && playerIds.Contains(owner))
                poms[owner]++;
        }

        berries[state.Player.PlayerId] = state.Player.OwnedBerries;
        for (int i = 0; i < state.EnemyCount; i++)
            berries[state.Enemies[i].PlayerId] = state.Enemies[i].OwnedBerries;

        var maxArenas = arenas.Values.Max();
        var topArenas = arenas.Where(x => x.Value == maxArenas).Select(x => x.Key).ToList();
        if (topArenas.Count == 1) return (topArenas[0], WinReason.MOST_ARENAS_CONTROLLED);

        var maxTerritories = topArenas.Max(p => territories[p]);
        var topTerritories = topArenas.Where(p => territories[p] == maxTerritories).ToList();
        if (topTerritories.Count == 1) return (topTerritories[0], WinReason.MOST_TERRITORY_CONTROLLED);

        var maxPoms = topTerritories.Max(p => poms[p]);
        var topPoms = topTerritories.Where(p => poms[p] == maxPoms).ToList();
        if (topPoms.Count == 1) return (topPoms[0], WinReason.MOST_POMS_OWNED);

        var maxBerries = topPoms.Max(p => berries[p]);
        var topBerries = topPoms.Where(p => berries[p] == maxBerries).ToList();
        if (topBerries.Count == 1) return (topBerries[0], WinReason.MOST_BERRIES_OWNED);

        return (topBerries[0], WinReason.RANDOM_ALGO);
    }

    private static void TakeActions(
        ref SimGameState state,
        short playerId,
        MctsSearchManager? mcts,
        Random rnd,
        MatchConfig matchConfig,
        BoardConfig boardConfig
    )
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
                var (pv, _) = mcts.Search(ref state, playerId, matchConfig, boardConfig);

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
                        matchConfig,
                        boardConfig,
                        rnd,
                        out chosenAction
                    )
                )
                    break;
            }

            state.ApplyAction(playerId, ref chosenAction, matchConfig, rnd);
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
        short pId,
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

    internal static bool CheckGameOver(ref SimGameState state, out int winner, out WinReason winReason)
    {
        winner = 0;
        winReason = WinReason.RANDOM_ALGO;

        var playerIds = new List<short> { state.Player.PlayerId };
        for (int i = 0; i < state.EnemyCount; i++)
            playerIds.Add(state.Enemies[i].PlayerId);

        var arenasCount = new Dictionary<short, int>();
        var isAlive = new Dictionary<short, bool>();

        foreach (var pId in playerIds)
        {
            arenasCount[pId] = 0;
            isAlive[pId] = false;
        }

        if (state.Player.OwnedBerries > 0) isAlive[state.Player.PlayerId] = true;
        for (int i = 0; i < state.EnemyCount; i++)
        {
            if (state.Enemies[i].OwnedBerries > 0)
                isAlive[state.Enemies[i].PlayerId] = true;
        }

        for (int i = 0; i < state.TerritoryCount; i++)
        {
            var owner = state.Territories[i].OwnerId;
            if (owner != -1 && isAlive.ContainsKey(owner))
            {
                isAlive[owner] = true;
                if (state.Territories[i].TileType == TileType.ARENA)
                    arenasCount[owner]++;
            }
        }

        for (int i = 0; i < state.PomCount; i++)
        {
            var owner = state.Poms[i].OwnerId;
            if (owner != -1 && isAlive.ContainsKey(owner))
                isAlive[owner] = true;
        }

        if (SimGameState.TotalArenas > 0)
        {
            foreach (var kvp in arenasCount)
            {
                if (kvp.Value == SimGameState.TotalArenas)
                {
                    winner = kvp.Key;
                    winReason = WinReason.ALL_ARENAS_CONTROLLED;
                    return true;
                }
            }
        }

        int aliveCount = 0;
        short lastAlive = 0;
        foreach (var kvp in isAlive)
        {
            if (kvp.Value)
            {
                aliveCount++;
                lastAlive = kvp.Key;
            }
        }

        if (aliveCount <= 1)
        {
            winner = aliveCount == 1 ? lastAlive : 0;
            winReason = WinReason.ONLY_PLAYER_WITH_POMS;
            return true;
        }

        return false;
    }

    internal static SimGameState CreateStateFromConfig(MatchConfig matchConfig, BoardConfig boardConfig)
    {
        short player1 = 1;

        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.TerritoryIndexMap.Clear();
        SimGameState.InitializeWaterRoutes(boardConfig.WaterRoutes);
        SimGameState.TotalArenas = 0;

        int terrIdx = 0;
        foreach (var tile in boardConfig.Tiles)
        {
            SimGameState.TileTypeMap[(tile.X, tile.Y)] = tile.Type;
            SimGameState.TerrainTypeMap[(tile.X, tile.Y)] = tile.Terrain;
            if (tile.Type == TileType.ARENA)
                SimGameState.TotalArenas++;

            SimGameState.TerritoryIndexMap[(tile.X, tile.Y)] = terrIdx;
            terrIdx++;
        }

        boardConfig.TileMap.Clear();
        foreach (var tile in boardConfig.Tiles)
            boardConfig.TileMap[(tile.X, tile.Y)] = tile;

        boardConfig.GraphEdges.Clear();
        var directions = new (int dx, int dy)[]
        {
            (1, 0),
            (1, -1),
            (0, -1),
            (-1, 0),
            (-1, 1),
            (0, 1),
        };

        foreach (var coord in boardConfig.TileMap.Keys)
        {
            boardConfig.GraphEdges[coord] = new List<(int x, int y)>();
            foreach (var dir in directions)
            {
                var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                if (boardConfig.TileMap.ContainsKey(neighbor))
                    boardConfig.GraphEdges[coord].Add(neighbor);
            }
        }

        foreach (var route in boardConfig.WaterRoutes)
        {
            if (route.Count < 2) continue;
            var start = route[0];
            var end = route[^1];
            var startCord = (start.X, start.Y);
            var endCord = (end.X, end.Y);

            if (boardConfig.TileMap.ContainsKey(startCord) && boardConfig.TileMap.ContainsKey(endCord))
            {
                if (!boardConfig.GraphEdges.ContainsKey(startCord))
                    boardConfig.GraphEdges[startCord] = new List<(int x, int y)>();
                if (!boardConfig.GraphEdges.ContainsKey(endCord))
                    boardConfig.GraphEdges[endCord] = new List<(int x, int y)>();

                boardConfig.GraphEdges[startCord].Add(endCord);
                boardConfig.GraphEdges[endCord].Add(startCord);
            }
        }

        SimGameState.NeighborMap.Clear();
        foreach (var kvp in boardConfig.GraphEdges)
            SimGameState.NeighborMap[(kvp.Key.x, kvp.Key.y)] = kvp.Value.Select(v => (v.x, v.y)).ToArray();

        SimGameState.DistToArenaMap.Clear();
        var queue = new Queue<(int x, int y)>();
        foreach (var kvp in SimGameState.TileTypeMap)
        {
            if (kvp.Value == TileType.ARENA)
            {
                queue.Enqueue(kvp.Key);
                SimGameState.DistToArenaMap[kvp.Key] = 0;
            }
        }

        while (queue.Count > 0)
        {
            var curr = queue.Dequeue();
            int currDist = SimGameState.DistToArenaMap[curr];

            if (SimGameState.NeighborMap.TryGetValue(curr, out var neighbors))
            {
                foreach (var n in neighbors)
                {
                    if (!SimGameState.DistToArenaMap.ContainsKey(n))
                    {
                        SimGameState.DistToArenaMap[n] = currDist + 1;
                        queue.Enqueue(n);
                    }
                }
            }
        }

        int maxPlayers = boardConfig.MaxPlayers;
        int maxTerritories = boardConfig.Tiles.Count;
        int maxPoms = 500;

        SimPlayer[] enemies = new SimPlayer[maxPlayers - 1];
        for (int i = 0; i < enemies.Length; i++)
            enemies[i] = new SimPlayer
            {
                PlayerId = (short)(2 + i),
                OwnedBerries = matchConfig.Economy.Start.Berries,
            };

        SimPom[] poms = new SimPom[maxPoms];
        SimTerritory[] territories = new SimTerritory[maxTerritories];

        var state = new SimGameState(enemies, poms, territories)
        {
            EnemyCount = maxPlayers - 1,
            PomCount = 0,
            TerritoryCount = 0,
            Player = new SimPlayer
            {
                PlayerId = player1,
                OwnedBerries = matchConfig.Economy.Start.Berries,
            },
            CurrentPhase = PhaseType.SUPPLY_PHASE,
            CurrentRound = 1
        };

        int pIndex = 1;
        foreach (var tile in boardConfig.Tiles)
        {
            state.Territories[state.TerritoryCount] = new SimTerritory
            {
                X = tile.X,
                Y = tile.Y,
                TileType = tile.Type,
                OwnerId = -1,
            };
            if (tile.Type == TileType.STARTFIELD)
            {
                if (pIndex <= maxPlayers)
                {
                    state.Territories[state.TerritoryCount].OwnerId = (short)pIndex;
                    pIndex++;
                }
            }
            state.TerritoryCount++;
        }

        return state;
    }
}
