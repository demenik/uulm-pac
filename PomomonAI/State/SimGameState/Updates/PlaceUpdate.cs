using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a PLACE_UPDATE message. </summary>
    public void ApplyPlaceUpdate(PlaceUpdateData placeUpdate, short playerId, GuidMapper mapper)
    {
        foreach (var b in placeUpdate.BerriesAmount)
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

        foreach (var p in placeUpdate.Poms)
        {
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

            AddPom(SimPom.FromPom(p, mapper));
        }
    }
}
