using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private void ApplyEndPhase(MatchConfig config, Random random)
    {
        for (int i = PomCount - 1; i >= 0; i--)
        {
            if (!Poms[i].Fed && random.NextDouble() < config.Match.PomFleeChance)
                RemovePomAt(i);
        }

        // Capture territories
        for (int t = 0; t < TerritoryCount; t++)
            UpdateTerritoryOwnership(Territories[t].X, Territories[t].Y, config);
    }
}
