using PomomonServer.Ingame.States;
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
    public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
        => Task.FromResult(false); // This phase does not allow any messages from the client.

    /// <inheritdoc />
    public override async Task StartAsync(int round)
    {
        var hungryPoms = Ingame.Board.AllPoms.Where(pom => !pom.Fed && !pom.IsNewThisRound).ToList();
        var fleeChance = Session.MatchConfig.Match.PomFleeChance;
        var pomsThatFled = hungryPoms
            .Where(_ => _random.NextDouble() < fleeChance)
            .ToList();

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

        var eliminatedPlayers = new List<Guid>();
        foreach (var player in Ingame.Participants)
        {
            if (player.IsEliminated)
                continue;

            var pomCount = Ingame.GetPomCount(player.Client.PlayerId);
            var territoryCount = Ingame.GetTerritoryCount(player.Client.PlayerId);

            if (pomCount == 0 && territoryCount == 0)
            {
                player.IsEliminated = true;
                eliminatedPlayers.Add(player.Client.PlayerId);
            }
        }

        await Session.BroadcastMessage(new EndMessageData
        {
            Poms = pomsThatFled,
            Territory = changedTerritories,
            EliminatedPlayers = eliminatedPlayers
        });

        await base.StartAsync(round);
    }
}
