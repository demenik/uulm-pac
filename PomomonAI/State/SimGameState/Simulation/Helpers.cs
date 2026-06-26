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
}
