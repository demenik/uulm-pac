using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private const double PreferredTerrainProbability = 0.7;

    private static int GetCost(PomType type, int costWater, int costPlant, int costFire)
    {
        return type switch
        {
            PomType.WATER => costWater,
            PomType.PLANT => costPlant,
            PomType.FIRE => costFire,
            _ => costWater,
        };
    }

    private readonly int GetPlayerBerries(short playerId)
    {
        if (Player.PlayerId == playerId)
            return Player.OwnedBerries;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].PlayerId == playerId)
                return Enemies[i].OwnedBerries;
        }
        return 0;
    }

    /// <summary> Returns true if the specified player is disqualified. </summary>
    public readonly bool IsPlayerDisqualified(short playerId)
    {
        if (Player.PlayerId == playerId)
            return Player.IsDisqualified;
        for (int i = 0; i < EnemyCount; i++)
        {
            if (Enemies[i].PlayerId == playerId)
                return Enemies[i].IsDisqualified;
        }
        return false;
    }

    private void RemovePom(short pomId)
    {
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].PomId == pomId)
            {
                RemovePomAt(i);
                break;
            }
        }
    }

    private void RemovePomAt(int index)
    {
        Poms[index] = Poms[--PomCount];
        Poms[PomCount] = default;
    }
}
