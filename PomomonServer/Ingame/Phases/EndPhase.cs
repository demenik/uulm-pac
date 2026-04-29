using PomomonServer.Models;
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

    /// <inheritdoc/>>
    public override PhaseType Type => PhaseType.END_PHASE;

    /// <inheritdoc />
    public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload) =>
        Task.FromResult(false); // This phase does not allow any messages from the client.

    /// <inheritdoc />
    public override async Task StartAsync(int round)
    {
        var hungryPoms = Ingame
            .Board.AllPoms.Where(pom => !pom.Fed && !pom.IsNewThisRound)
            .ToList();
        var fleeChance = Session.MatchConfig.Match.PomFleeChance;
        var pomsThatFled = hungryPoms.Where(_ => _random.NextDouble() < fleeChance).ToList();

        foreach (var pom in pomsThatFled)
        {
            Ingame.Board.RemovePom(pom);
        }

        foreach (var pom in Ingame.Board.AllPoms)
        {
            pom.IsNewThisRound = false;
        }

        var changedTerritories = Ingame.GetChangedTerritories();

        Ingame.ApplyTerritoryOwnershipChanges(changedTerritories);

        var eliminatedPlayers = Ingame
            .Participants.Where(p =>
                !p.IsEliminated
                && Ingame.Board.GetPomCount(p.Client.PlayerId) == 0
                && Ingame.Board.GetTerritoryCount(p.Client.PlayerId) == 0
            )
            .ToList();

        foreach (var player in eliminatedPlayers)
        {
            player.IsEliminated = true;
        }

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
            await Ingame.HandleVictory(victory.Value.WinnerId, victory.Value.Reason);
            return;
        }

        await base.StartAsync(round);
    }

    private (Guid WinnerId, WinReason Reason)? CheckVictory(int round)
    {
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

            // 1. Most Arenas
            var maxArenas = candidates.Max(p =>
                Ingame.Board.GetArenaCount(p.Client.PlayerId, Session.BoardConfig)
            );
            candidates = candidates
                .Where(p =>
                    Ingame.Board.GetArenaCount(p.Client.PlayerId, Session.BoardConfig) == maxArenas
                )
                .ToList();
            if (candidates.Count == 1)
                return (candidates[0].Client.PlayerId, WinReason.MOST_ARENAS_CONTROLLED);

            // 2. Most Territories
            var maxTerritories = candidates.Max(p => Ingame.Board.GetTerritoryCount(p.Client.PlayerId));
            candidates = candidates
                .Where(p =>
                    Ingame.Board.GetTerritoryCount(p.Client.PlayerId) == maxTerritories
                )
                .ToList();
            if (candidates.Count == 1)
                return (candidates[0].Client.PlayerId, WinReason.MOST_TERRITORY_CONTROLLED);

            // 3. Most Poms
            var maxPoms = candidates.Max(p => Ingame.Board.GetPomCount(p.Client.PlayerId));
            candidates = candidates
                .Where(p => Ingame.Board.GetPomCount(p.Client.PlayerId) == maxPoms)
                .ToList();
            if (candidates.Count == 1)
                return (candidates[0].Client.PlayerId, WinReason.MOST_POMS_OWNED);

            // 4. Most Berries
            var maxBerries = candidates.Max(p => p.Berries);
            candidates = candidates.Where(p => p.Berries == maxBerries).ToList();
            if (candidates.Count == 1)
                return (candidates[0].Client.PlayerId, WinReason.MOST_BERRIES_OWNED);

            // 5. Random
            var winner = candidates[_random.Next(candidates.Count)];
            return (winner.Client.PlayerId, WinReason.RANDOM_ALGO);
        }

        return null;
    }
}
