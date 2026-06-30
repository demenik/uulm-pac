using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a MOVE_UPDATE message. </summary>
    public void ApplyMoveUpdate(MoveUpdateData moveUpdate, short playerId, GuidMapper mapper)
    {
        foreach (var b in moveUpdate.BerriesAmount)
        {
            if (mapper.GetOrAdd(b.PlayerId) == playerId)
            {
                Player.PlayerId = playerId;
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                int idx = GetEnemyIndex(mapper.GetOrAdd(b.PlayerId));
                if (idx != -1)
                {
                    Enemies[idx].OwnedBerries = b.Total;
                    Enemies[idx].SpentBerries = b.Spent;
                    Enemies[idx].GainedBerries = b.Gained;
                }
            }
        }

        // Apply moved poms
        foreach (var p in moveUpdate.Poms)
        {
            int idx = GetPomIndex(mapper.GetOrAdd(p.PomId));
            if (idx != -1)
                Poms[idx] = SimPom.FromPom(p, mapper);
        }
    }
}
