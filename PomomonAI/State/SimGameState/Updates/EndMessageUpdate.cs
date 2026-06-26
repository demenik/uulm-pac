using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies an END_MESSAGE. </summary>
    public void ApplyEndMessage(EndMessageData endMessage, GuidMapper mapper)
    {
        foreach (var p in endMessage.Poms)
        {
            RemovePom(mapper.GetOrAdd(p.PomId));
        }

        foreach (var t in endMessage.Territory)
        {
            if (TerritoryIndexMap.TryGetValue((t.X, t.Y), out int idx))
            {
                Territories[idx].OwnerId = t.OwnerId.HasValue
                    ? mapper.GetOrAdd(t.OwnerId.Value)
                    : (short)-1;
            }
        }

        // Mark players as disqualified instead of removing them
        foreach (var elim in endMessage.EliminatedPlayers)
        {
            short mappedElim = mapper.GetOrAdd(elim);
            if (Player.PlayerId == mappedElim)
            {
                Player.IsDisqualified = true;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mappedElim)
                    {
                        Enemies[i].IsDisqualified = true;
                        break;
                    }
                }
            }
        }
    }
}
