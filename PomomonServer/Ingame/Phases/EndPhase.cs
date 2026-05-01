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

        var changedTerritories = Ingame.GetChangedTerritories();

        Ingame.ApplyTerritoryOwnershipChanges(changedTerritories);

        var eliminatedPlayers = new List<IngamePlayer>();
        foreach (var player in Ingame.Participants)
        {
            if (player.IsEliminated) continue;

            player.UpdateMostUsedPomType();

            if (Ingame.Board.GetPomCount(player.Client.PlayerId) == 0
               && Ingame.Board.GetTerritoryCount(player.Client.PlayerId) == 0)
            {
                player.IsEliminated = true;
                eliminatedPlayers.Add(player);
            }
        }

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

        // 3. Max rounds reached
        if (round >= Session.MatchConfig.Match.MaxRounds)
        {
            // TODO: Implement victory logic for max rounds reached
            return (
                playersWithResources.FirstOrDefault()?.Client.PlayerId ?? Guid.Empty,
                WinReason.MOST_ARENAS_CONTROLLED
            );
        }

        return null;
    }
}
