using PomomonAI.MCTS;
using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Maps a <see cref="PomomonShared.Models.TerrainType"/> to a list of preferred <see cref="PomomonShared.Models.PomType"/>s.
    /// To access the preferences, cast the <see cref="PomomonShared.Models.TerrainType"/> enum to an integer and use it as the index.
    /// Example: <c>TerrainPrefs[(int)terrainType]</c>.
    /// Index 0: SAVANNA, Index 1: GLACIER, Index 2: FOREST, Index 3: CANYON, Index 4: VOLCANICSOIL, Index 5: SWAMP.
    /// </summary>
    private static readonly PomType[][] TerrainPrefs = new PomType[][]
    {
        new[] { PomType.FIRE },
        new[] { PomType.WATER },
        new[] { PomType.PLANT },
        new[] { PomType.FIRE, PomType.WATER },
        new[] { PomType.FIRE, PomType.PLANT },
        new[] { PomType.WATER, PomType.PLANT },
    };

    /// <summary>
    /// Attempts to generate a single random valid placement action for the given player.
    /// Selects a random active territory owned by the player and a random affordable PomType based on terrain preferences,
    /// then places a random number of Poms (up to the maximum affordable and the territory's capacity limit) at once.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player taking the action.</param>
    /// <param name="config">The match configuration containing cost and maximum capacity limits.</param>
    /// <param name="random">The random number generator to use.</param>
    /// <param name="action">The generated placement action, if successful.</param>
    /// <returns>True if a valid placement action was generated, false otherwise.</returns>
    public readonly bool TryGetRandomPlacementAction(
        short playerId,
        MatchConfig config,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        if (GetPlayer(playerId).IsDisqualified)
            return false;

        config ??= MatchConfig.Default;
        random ??= Random.Shared;

        int remainingBerries = GetPlayer(playerId).OwnedBerries;

        int minCost = Math.Min(CostWater, Math.Min(CostPlant, CostFire));
        if (remainingBerries < minCost)
            return false;

        // Calculate expected income and current maintenance
        int expectedIncome = 0;
        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId == playerId)
            {
                expectedIncome += config.Economy.Income.Tile;
                if (Territories[i].TileType == TileType.BERRYFARM)
                    expectedIncome += config.Economy.Income.FarmBonus;
            }
        }

        int GetMaint(PomType type) => type switch
        {
            PomType.WATER => HungerWater,
            PomType.PLANT => HungerPlant,
            PomType.FIRE => HungerFire,
            _ => HungerWater
        };

        int currentMaintenance = 0;
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId)
            {
                currentMaintenance += GetMaint(Poms[i].Type);
                if (
                    TileTypeMap.TryGetValue((Poms[i].X, Poms[i].Y), out var tileType)
                    && tileType == TileType.ARENA
                )
                    currentMaintenance += ArenaExtraHunger;
            }
        }

        int safeBerries = remainingBerries + expectedIncome - currentMaintenance;
        if (safeBerries < minCost)
            return false;

        Span<int> ownedIndices = stackalloc int[TerritoryCount];
        int ownedCount = 0;
        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId == playerId)
                ownedIndices[ownedCount++] = i;
        }

        if (ownedCount == 0)
            return false;

        // Shuffle owned territories
        for (int i = 0; i < ownedCount; i++)
        {
            int swapIdx = i + random.Next(ownedCount - i);
            int temp = ownedIndices[i];
            ownedIndices[i] = ownedIndices[swapIdx];
            ownedIndices[swapIdx] = temp;
        }

        Span<PomType> affordableTypes = stackalloc PomType[3];

        for (int j = 0; j < ownedCount; j++)
        {
            ref var t = ref Territories[ownedIndices[j]];
            var tileType = t.TileType;

            int maxPoms = 5;
            if (
                config.Match.MaxPoms != null
                && config.Match.MaxPoms.TryGetValue(tileType, out var limit)
            )
                maxPoms = limit;

            int myPomsOnTarget = 0;
            for (int p = 0; p < PomCount; p++)
            {
                if (Poms[p].OwnerId == playerId && Poms[p].X == t.X && Poms[p].Y == t.Y)
                    myPomsOnTarget++;
            }

            if (myPomsOnTarget >= maxPoms)
                continue;

            int affordableCount = 0;
            if (remainingBerries >= CostWater && safeBerries >= CostWater + GetMaint(PomType.WATER))
                affordableTypes[affordableCount++] = PomType.WATER;
            if (remainingBerries >= CostPlant && safeBerries >= CostPlant + GetMaint(PomType.PLANT))
                affordableTypes[affordableCount++] = PomType.PLANT;
            if (remainingBerries >= CostFire && safeBerries >= CostFire + GetMaint(PomType.FIRE))
                affordableTypes[affordableCount++] = PomType.FIRE;

            if (affordableCount == 0)
                continue;

            PomType chosenType = affordableTypes[random.Next(affordableCount)];

            // Terrain preferences
            var preferredTypes = Array.Empty<PomType>();
            var terrain = t.TerrainType;
            preferredTypes =
                (int)terrain >= 0 && (int)terrain < TerrainPrefs.Length
                    ? TerrainPrefs[(int)terrain]
                    : Array.Empty<PomType>();

            if (preferredTypes.Length > 0 && random.NextDouble() < PreferredTerrainProbability)
            {
                int preferredIdx = random.Next(preferredTypes.Length);
                var candidate = preferredTypes[preferredIdx];
                int cost = GetCost(candidate, CostWater, CostPlant, CostFire);
                int maint = GetMaint(candidate);

                if (remainingBerries >= cost && safeBerries >= cost + maint)
                {
                    chosenType = candidate;
                }
                else if (preferredTypes.Length > 1)
                {
                    var otherCandidate = preferredTypes[1 - preferredIdx];
                    int otherCost = GetCost(otherCandidate, CostWater, CostPlant, CostFire);
                    int otherMaint = GetMaint(otherCandidate);
                    if (remainingBerries >= otherCost && safeBerries >= otherCost + otherMaint)
                        chosenType = otherCandidate;
                }
            }

            int costChosen = GetCost(chosenType, CostWater, CostPlant, CostFire);
            int maintChosen = GetMaint(chosenType);
            int maxPomsForTile = maxPoms - myPomsOnTarget;
            int maxAffordable = remainingBerries / costChosen;
            int maxSafe = safeBerries / (costChosen + maintChosen);
            int maxToPlace = Math.Min(maxPomsForTile, Math.Min(maxAffordable, maxSafe));

            int placeCount = maxToPlace > 1 ? random.Next(1, maxToPlace + 1) : 1;

            action = new MCTS.Action
            {
                Type = ActionType.Placement,
                PlaceX = t.X,
                PlaceY = t.Y,
                PlaceWaterCount = chosenType == PomType.WATER ? placeCount : 0,
                PlacePlantCount = chosenType == PomType.PLANT ? placeCount : 0,
                PlaceFireCount = chosenType == PomType.FIRE ? placeCount : 0
            };
            return true;
        }

        return false;
    }
}
