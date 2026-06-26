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

        foreach (var p in placeUpdate.Poms)
        {
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

            Poms[PomCount++] = SimPom.FromPom(p, mapper);
        }
    }
}
