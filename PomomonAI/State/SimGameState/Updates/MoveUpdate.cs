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
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mapper.GetOrAdd(b.PlayerId))
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        break;
                    }
                }
            }
        }

        // Apply moved poms
        foreach (var p in moveUpdate.Poms)
        {
            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].PomId == mapper.GetOrAdd(p.PomId))
                {
                    Poms[i] = SimPom.FromPom(p, mapper);
                    break;
                }
            }
        }
    }
}
