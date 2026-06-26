using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private void ApplySupplyPhase(MatchConfig config, Random random)
    {
        // 1. Calculate Income
        Span<int> territories = stackalloc int[EnemyCount + 1];
        Span<int> farms = stackalloc int[EnemyCount + 1];
        territories.Clear();
        farms.Clear();

        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId != -1)
            {
                short ownerId = Territories[i].OwnerId;
                int idx = -1;
                if (ownerId == Player.PlayerId) idx = 0;
                else
                {
                    for (int e = 0; e < EnemyCount; e++)
                    {
                        if (Enemies[e].PlayerId == ownerId)
                        {
                            idx = e + 1;
                            break;
                        }
                    }
                }

                if (idx != -1)
                {
                    territories[idx]++;
                    if (
                        TileTypeMap.TryGetValue(
                            (Territories[i].X, Territories[i].Y),
                            out var tileType
                        )
                        && tileType == TileType.BERRYFARM
                    )
                        farms[idx]++;
                }
            }
        }

        int incomeTile = config.Economy.Income.Tile;
        int incomeFarm = config.Economy.Income.FarmBonus;

        Player.OwnedBerries += territories[0] * incomeTile + farms[0] * incomeFarm;
        for (int i = 0; i < EnemyCount; i++)
        {
            Enemies[i].OwnedBerries += territories[i + 1] * incomeTile + farms[i + 1] * incomeFarm;
        }

        // 2. Reset hunger and shuffle Pom feeding order
        Span<int> pomIndices = stackalloc int[PomCount];
        for (int i = 0; i < PomCount; i++)
        {
            Poms[i].Fed = false;
            int swapIdx = random.Next(i + 1);
            pomIndices[i] = pomIndices[swapIdx];
            pomIndices[swapIdx] = i;
        }

        for (int j = 0; j < PomCount; j++)
        {
            int i = pomIndices[j];
            short ownerId = Poms[i].OwnerId;
            int idx = -1;
            if (ownerId == Player.PlayerId) idx = 0;
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Enemies[e].PlayerId == ownerId)
                    {
                        idx = e + 1;
                        break;
                    }
                }
            }

            if (idx == -1) continue;

            int hunger = Poms[i].Type switch
            {
                PomType.WATER => HungerWater,
                PomType.PLANT => HungerPlant,
                PomType.FIRE => HungerFire,
                _ => HungerWater,
            };
            if (
                TileTypeMap.TryGetValue((Poms[i].X, Poms[i].Y), out var pomTileType)
                && pomTileType == TileType.ARENA
            )
                hunger += ArenaExtraHunger;

            if (idx == 0)
            {
                if (Player.OwnedBerries >= hunger)
                {
                    Player.OwnedBerries -= hunger;
                    Poms[i].Fed = true;
                }
            }
            else
            {
                if (Enemies[idx - 1].OwnedBerries >= hunger)
                {
                    Enemies[idx - 1].OwnedBerries -= hunger;
                    Poms[i].Fed = true;
                }
            }
        }
    }
}
