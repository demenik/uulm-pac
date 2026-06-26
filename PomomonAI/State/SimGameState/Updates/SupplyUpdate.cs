using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a SUPPLY_UPDATE message to update this state. </summary>
    /// <param name="supply">The supply update data from the server.</param>
    /// <param name="playerId">The AI's own player ID to identify its berry info.</param>
    /// <param name="mapper">The GuidMapper instance.</param>
    public void ApplySupplyUpdate(SupplyUpdateData supply, short playerId, GuidMapper mapper)
    {
        foreach (var b in supply.BerriesAmount)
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
                bool found = false;
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mapper.GetOrAdd(b.PlayerId))
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    if (EnemyCount >= Enemies.Length)
                        Array.Resize(ref Enemies, Enemies.Length == 0 ? 4 : Enemies.Length * 2);

                    Enemies[EnemyCount++] = new SimPlayer
                    {
                        PlayerId = mapper.GetOrAdd(b.PlayerId),
                        OwnedBerries = b.Total,
                        SpentBerries = b.Spent,
                        GainedBerries = b.Gained,
                        IsDisqualified = false,
                    };
                }
            }
        }

        PomCount = 0;
        foreach (var p in supply.Poms)
        {
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

            Poms[PomCount++] = SimPom.FromPom(p, mapper);
        }
    }
}
