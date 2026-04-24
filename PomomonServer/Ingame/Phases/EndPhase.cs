using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame.Phases;

public class EndPhase : IngamePhase
{

    public override PhaseType Type => PhaseType.END_PHASE;

    public EndPhase(IngameClass ingame, Session session)
        : base(ingame, session) { }

    public override Task StartAsync(int round)
    {
        return base.StartAsync(round);
    }


    /// <inheritdoc />
    public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
        => Task.FromResult(false); // This phase does not allow any messages from the client.

}
