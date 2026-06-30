using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a FIGHT_UPDATE message. </summary>
    public void ApplyFightUpdate(FightUpdateData fightUpdate, GuidMapper mapper)
    {
        foreach (var attack in fightUpdate.Attacks)
        {
            for (int i = PomCount - 1; i >= 0; i--)
            {
                if (Poms[i].X == attack.X && Poms[i].Y == attack.Y)
                {
                    if (
                        Poms[i].OwnerId == mapper.GetOrAdd(attack.Attacker)
                        || Poms[i].OwnerId == mapper.GetOrAdd(attack.Target)
                    )
                    {
                        if (!attack.Poms.Contains(mapper.GetGuid(Poms[i].PomId)))
                        {
                            RemovePomAt(i);
                        }
                    }
                }
            }
        }
    }
}
