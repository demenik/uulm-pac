using PomomonAI.Configuration;
using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tools;

public static partial class ArenaRunner
{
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
}

