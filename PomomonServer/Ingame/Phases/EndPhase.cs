using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame.Phases;

/// <summary>
/// Represents the end phase of a round, where the server finalizes the state of the game,
/// including feeding Poms, updating territory ownership, and eliminating players as necessary.
/// </summary>
public class EndPhase : IngamePhase
{
    private readonly Random _random = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="EndPhase"/> class.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The current session.</param>
    public EndPhase(IngameClass ingame, Session session)
        : base(ingame, session) { }

    /// <inheritdoc />
    public override PhaseType Type => PhaseType.END_PHASE;

    /// <inheritdoc />
    public override bool HasSubmittedAction(Guid playerId) => true;

    /// <inheritdoc />
    public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload) =>
        Task.FromResult(false); // This phase does not allow any messages from the client.

    /// <summary>
    /// Maintains a history of player statistics at the end of each round for the victory-screen.
    /// Key is the round number, value is a mapping from player ID to their statistics snapshot.
    /// </summary>
    public Dictionary<int, Dictionary<Guid, RoundPlayerSnapshot>> RoundHistory => Ingame.RoundHistory;

    /// <inheritdoc />
    public override async Task StartAsync(int round)
    {
        await base.StartAsync(round);

        var hungryPoms = Ingame
            .Board.AllPoms.Where(pom => !pom.Fed && !pom.IsNewThisRound)
            .ToList();

        var pomsThatFled = hungryPoms
            .Where(_ => _random.NextDouble() < Session.MatchConfig.Match.PomFleeChance)
            .ToList();

        var fledGroups = pomsThatFled
            .GroupBy(p => p.OwnerId)
            .ToList();

        foreach (var group in fledGroups)
        {
            var owner = Ingame.GetPlayer(group.Key);
            owner?.TrackFledPoms(group.Count());

            foreach (var pom in group)
            {
                Ingame.Board.RemovePom(pom);
            }
        }

        foreach (var pom in Ingame.Board.AllPoms)
        {
            pom.IsNewThisRound = false;
        }

        var changedTerritories = GetChangedTerritories();

        ApplyTerritoryOwnershipChanges(changedTerritories);

        var eliminatedPlayers = new List<IngamePlayer>();
        foreach (var player in Ingame.Participants)
        {
            player.UpdateMostUsedPomType();

            if (Ingame.Board.GetPomCount(player.Client.PlayerId) == 0
               && Ingame.Board.GetTerritoryCount(player.Client.PlayerId) == 0)
            {
                player.IsEliminated = true;
                eliminatedPlayers.Add(player);
            }
        }

        SaveRoundSnapshot();

        await Session.BroadcastMessage(
            new EndMessageData
            {
                Poms = pomsThatFled,
                Territory = changedTerritories,
                EliminatedPlayers = eliminatedPlayers.Select(p => p.Client.PlayerId).ToList(),
            }
        );

        // VICTORY CHECK
        var victory = CheckVictory(round);
        if (victory != null)
        {
            await HandleVictory(victory.Value.WinnerId, victory.Value.Reason);
            await Ingame.DisconnectAllPlayerAndDeleteSession();
            return;
        }
    }

    private (Guid WinnerId, WinReason Reason)? CheckVictory(int round)
    {
        if (Ingame.LastRemainingPlayerId.HasValue)
        {
            return (Ingame.LastRemainingPlayerId.Value, WinReason.ONLY_PLAYER_WITH_POMS);
        }

        var totalArenas = Session.BoardConfig.Tiles.Count(t => t.Type == TileType.ARENA);

        // 1. All arenas controlled
        if (totalArenas > 0)
        {
            foreach (var player in Ingame.Participants)
            {
                if (
                    Ingame.Board.GetArenaCount(player.Client.PlayerId, Session.BoardConfig)
                    == totalArenas
                )
                {
                    return (player.Client.PlayerId, WinReason.ALL_ARENAS_CONTROLLED);
                }
            }
        }

        // 2. Only player with Poms and territories
        var playersWithResources = Ingame
            .Participants.Where(p =>
                Ingame.Board.GetPomCount(p.Client.PlayerId) > 0
                || Ingame.Board.GetTerritoryCount(p.Client.PlayerId) > 0
            )
            .ToList();

        if (playersWithResources.Count == 1)
        {
            return (playersWithResources[0].Client.PlayerId, WinReason.ONLY_PLAYER_WITH_POMS);
        }

        // 3. Max rounds reached - Cascading Tie-Breaker
        if (round >= Session.MatchConfig.Match.MaxRounds)
        {
            var candidates = Ingame.Participants.Where(p => !p.IsEliminated).ToList();
            if (!candidates.Any())
                return (Guid.Empty, WinReason.RANDOM_ALGO);

            var scored = candidates
                .Select(p =>
                    (
                        Player: p,
                        Score: (
                            Arenas: Ingame.Board.GetArenaCount(
                                p.Client.PlayerId,
                                Session.BoardConfig
                            ),
                            Territories: Ingame.Board.GetTerritoryCount(p.Client.PlayerId),
                            Poms: Ingame.Board.GetPomCount(p.Client.PlayerId),
                            Berries: p.Berries
                        )
                    )
                )
                .ToList();

            // Tuples are compared from left (arenas) to right (berries) by default
            var maxScore = scored.Max(x => x.Score);
            var winners = scored.Where(x => x.Score == maxScore).ToList();

            var winner = winners.Count == 1 ? winners[0] : winners[_random.Next(winners.Count)];
            var reason = DetermineReason(scored, winner.Score);

            return (winner.Player.Client.PlayerId, reason);
        }

        return null;
    }

    /// <summary>
    /// Find the winning criteria.
    /// Checks the hierarchy of tie-breakers: Arenas > Territories > Poms > Berries.
    /// </summary>
    /// <param name="allScored">The list of all participants and their pre-calculated scores.</param>
    /// <param name="top">The highest score tuple achieved in the match.</param>
    /// <returns>The <see cref="WinReason"/> describing why the player won.</returns>
    private WinReason DetermineReason(
        List<(
            IngamePlayer Player,
            (int Arenas, int Territories, int Poms, int Berries) Scores
        )> allScored,
        (int Arenas, int Territories, int Poms, int Berries) top
    )
    {
        if (allScored.Count(x => x.Scores.Arenas == top.Arenas) == 1)
            return WinReason.MOST_ARENAS_CONTROLLED;

        if (
            allScored.Count(x =>
                x.Scores.Arenas == top.Arenas && x.Scores.Territories == top.Territories
            ) == 1
        )
            return WinReason.MOST_TERRITORY_CONTROLLED;

        if (
            allScored.Count(x =>
                x.Scores.Arenas == top.Arenas
                && x.Scores.Territories == top.Territories
                && x.Scores.Poms == top.Poms
            ) == 1
        )
            return WinReason.MOST_POMS_OWNED;

        if (
            allScored.Count(x =>
                x.Scores.Arenas == top.Arenas
                && x.Scores.Territories == top.Territories
                && x.Scores.Poms == top.Poms
                && x.Scores.Berries == top.Berries
            ) == 1
        )
            return WinReason.MOST_BERRIES_OWNED;

        return WinReason.RANDOM_ALGO;
    }

    /// <summary>
    /// Handles the victory of a player, broadcasting the result and stopping the game.
    /// </summary>
    /// <param name="winnerId">The ID of the winner.</param>
    /// <param name="reason">The reason for victory.</param>
    public async Task HandleVictory(Guid winnerId, WinReason reason)
    {
        Ingame.CancelPhaseTimer();
        Ingame.CurrentPhase = null;

        var victoryData = new VictoryData
        {
            PomomonArenaChampion = winnerId,
            WinReason = reason,
            PlayerStats = Ingame.AllParticipants.Select(p => p.Stats).ToList(),
            RoundStats = RoundHistory.ToDictionary(kvp => kvp.Key.ToString(), kvp => kvp.Value),
        };

        await Session.BroadcastMessage(victoryData);

        // Give WebSocket clients one scheduler turn to process the terminal text
        // frame before the session cleanup sends the close frame.
        await Task.Delay(250);
    }

    /// <summary>
    /// Saves a snapshot of the current game state for all players at the end of a round, storing it in the RoundHistory dictionary.
    /// </summary>
    public void SaveRoundSnapshot()
    {
        RoundHistory[Ingame.CurrentRound] = Ingame.AllParticipants.ToDictionary(
            p => p.Client.PlayerId,
            p => new RoundPlayerSnapshot
            {
                TerritoryCount = Ingame.Board.GetTerritoryCount(p.Client.PlayerId),
                PomCount = Ingame.Board.GetPomCount(p.Client.PlayerId),
                BerryCount = p.Berries,
                WonFights = p.WonFightsThisRound,
                ArenaCount = Ingame.Board.GetArenaCount(p.Client.PlayerId, Session.BoardConfig),
                BerryFarmCount = Ingame.Board.GetFarmCount(p.Client.PlayerId, Session.BoardConfig),
            }
        );
    }

    /// <summary>
    /// Returns a list of territories that have changed ownership throughout a round.
    /// </summary>
    /// <returns></returns>
    public List<Territory> GetChangedTerritories()
    {
        var changedTerritories = new List<Territory>();
        var listMinPomsForCapture = Session.MatchConfig.Match.PomsToCaptureTile;

        foreach (var (coords, state) in Ingame.Board.Territories)
        {
            var teamCounts = state
                .Teams.Select(t => new { OwnerId = t.Key, Count = t.Value.TotalCount })
                .OrderByDescending(x => x.Count)
                .ToList();

            if (teamCounts.Count == 0)
                continue;

            var strongest = teamCounts[0];

            var hasTieForFirst = teamCounts.Count > 1 && teamCounts[1].Count == strongest.Count;
            if (hasTieForFirst)
                continue;

            if (!Session.BoardConfig.TileMap.TryGetValue(coords, out var tile))
                continue;

            int minPomsForCapture = tile.Type switch
            {
                TileType.NORMAL => listMinPomsForCapture.GetValueOrDefault(TileType.NORMAL),
                TileType.ARENA => listMinPomsForCapture.GetValueOrDefault(TileType.ARENA),
                TileType.BERRYFARM => listMinPomsForCapture.GetValueOrDefault(TileType.BERRYFARM),
                TileType.STARTFIELD => listMinPomsForCapture.GetValueOrDefault(TileType.STARTFIELD),
                _ => listMinPomsForCapture.GetValueOrDefault(TileType.NORMAL),
            };

            if (strongest.Count < minPomsForCapture)
                continue;

            if (state.OwnerPlayerId == strongest.OwnerId)
                continue;

            changedTerritories.Add(
                new Territory
                {
                    X = coords.X,
                    Y = coords.Y,
                    OwnerId = strongest.OwnerId,
                }
            );
        }

        return changedTerritories;
    }

    /// <summary>
    /// Applies the specified territory ownership changes to the board state and saves a snapshot of the game state after applying the changes.
    /// </summary>
    /// <param name="changes">ChangedTerritories</param>
    public void ApplyTerritoryOwnershipChanges(List<Territory> changes)
    {
        foreach (var change in changes)
        {
            var state = Ingame.Board.GetOrCreateTerritory(change.X, change.Y);

            if (state.OwnerPlayerId != change.OwnerId)
            {
                if (state.OwnerPlayerId.HasValue)
                {
                    var previousOwner = Ingame.GetPlayer(state.OwnerPlayerId.Value);
                    previousOwner?.TrackLostTile();
                }
                if (change.OwnerId.HasValue)
                {
                    var newOwner = Ingame.GetPlayer(change.OwnerId.Value);
                    newOwner?.TrackGainedTile();
                }
            }

            state.OwnerPlayerId = change.OwnerId;
        }
    }
}
