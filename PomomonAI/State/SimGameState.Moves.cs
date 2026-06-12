using PomomonShared.Models;
using System;
using System.Collections.Generic;
using PomomonAI.DUCT;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Generates a random list of valid placement actions for the given player.
    /// Distributes Poms randomly on controlled territories as long as the berry supply lasts,
    /// roughly respecting terrain preferences.
    /// </summary>
    public readonly List<DUCT.Action> GenerateRandomPlacementActions(
        Guid playerId,
        MatchConfig config,
        Random random
    )
    {
        config ??= MatchConfig.Default;
        random ??= new Random();

        var actions = new List<DUCT.Action>();

        // 1. Find player's owned territories
        var ownedTerritories = new List<SimTerritory>();
        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId == playerId)
            {
                ownedTerritories.Add(Territories[i]);
            }
        }

        if (ownedTerritories.Count == 0)
            return actions;

        // 2. Get player's berry count
        int remainingBerries = 0;
        if (Player.PlayerId == playerId)
        {
            remainingBerries = Player.OwnedBerries;
        }
        else
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                if (Enemies[i].PlayerId == playerId)
                {
                    remainingBerries = Enemies[i].OwnedBerries;
                    break;
                }
            }
        }

        // 3. Get Pom costs
        int costWater = config.Poms.TryGetValue(PomType.WATER, out var wStats) ? wStats.Cost : 2;
        int costPlant = config.Poms.TryGetValue(PomType.PLANT, out var pStats) ? pStats.Cost : 3;
        int costFire = config.Poms.TryGetValue(PomType.FIRE, out var fStats) ? fStats.Cost : 4;

        if (costWater <= 0) costWater = 2;
        if (costPlant <= 0) costPlant = 3;
        if (costFire <= 0) costFire = 4;

        int minCost = Math.Min(costWater, Math.Min(costPlant, costFire));

        // 4. Track placements by coordinate (X, Y) -> (water, plant, fire)
        var placements = new Dictionary<(int X, int Y), (int water, int plant, int fire)>();

        // Pre-calculate initial Poms per territory owned by player
        var currentPomsCount = new Dictionary<(int X, int Y), int>();
        foreach (var t in ownedTerritories)
        {
            int count = 0;
            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].X == t.X && Poms[i].Y == t.Y && Poms[i].OwnerId == playerId)
                {
                    count++;
                }
            }
            currentPomsCount[(t.X, t.Y)] = count;
        }

        // 5. Build list of active territories (those that are not at their maximum capacity limit)
        var activeTerritories = new List<SimTerritory>(ownedTerritories);

        while (activeTerritories.Count > 0 && remainingBerries >= minCost)
        {
            // Pick a random territory
            int idx = random.Next(activeTerritories.Count);
            var t = activeTerritories[idx];
            var coord = (t.X, t.Y);

            // Get max capacity limit for this tile type
            var tileType = TileTypeMap[t.X, t.Y];
            int maxPoms = 5;
            if (config.Match.MaxPoms != null && config.Match.MaxPoms.TryGetValue(tileType, out var limit))
            {
                maxPoms = limit;
            }

            int current = currentPomsCount[coord];
            placements.TryGetValue(coord, out var placed);
            int total = current + placed.water + placed.plant + placed.fire;

            if (total >= maxPoms)
            {
                activeTerritories.RemoveAt(idx);
                continue;
            }

            // Determine preferred PomType based on terrain
            var terrain = TerrainTypeMap[t.X, t.Y];
            var preferredTypes = new List<PomType>();
            switch (terrain)
            {
                case TerrainType.SAVANNA:
                    preferredTypes.Add(PomType.FIRE);
                    break;
                case TerrainType.GLACIER:
                    preferredTypes.Add(PomType.WATER);
                    break;
                case TerrainType.FOREST:
                    preferredTypes.Add(PomType.PLANT);
                    break;
                case TerrainType.CANYON:
                    preferredTypes.Add(PomType.FIRE);
                    preferredTypes.Add(PomType.WATER);
                    break;
                case TerrainType.VOLCANICSOIL:
                    preferredTypes.Add(PomType.FIRE);
                    preferredTypes.Add(PomType.PLANT);
                    break;
                case TerrainType.SWAMP:
                    preferredTypes.Add(PomType.WATER);
                    preferredTypes.Add(PomType.PLANT);
                    break;
            }

            // Choose PomType
            PomType chosenType = PomType.WATER;
            bool chosen = false;

            // 70% chance to choose a preferred type if available
            if (preferredTypes.Count > 0 && random.NextDouble() < 0.70)
            {
                // Shuffle preferred types or pick one randomly
                int preferredIdx = random.Next(preferredTypes.Count);
                var candidate = preferredTypes[preferredIdx];
                int cost = GetCost(candidate, costWater, costPlant, costFire);

                if (remainingBerries >= cost)
                {
                    chosenType = candidate;
                    chosen = true;
                }
                else if (preferredTypes.Count > 1)
                {
                    // Try the other preferred type
                    var otherCandidate = preferredTypes[1 - preferredIdx];
                    int otherCost = GetCost(otherCandidate, costWater, costPlant, costFire);
                    if (remainingBerries >= otherCost)
                    {
                        chosenType = otherCandidate;
                        chosen = true;
                    }
                }
            }

            // Fallback: 30% chance or if preferred type wasn't affordable
            if (!chosen)
            {
                var affordableTypes = new List<PomType>();
                if (remainingBerries >= costWater) affordableTypes.Add(PomType.WATER);
                if (remainingBerries >= costPlant) affordableTypes.Add(PomType.PLANT);
                if (remainingBerries >= costFire) affordableTypes.Add(PomType.FIRE);

                if (affordableTypes.Count > 0)
                {
                    chosenType = affordableTypes[random.Next(affordableTypes.Count)];
                    chosen = true;
                }
            }

            if (!chosen)
            {
                // Can't afford anything on this territory anymore
                activeTerritories.RemoveAt(idx);
                continue;
            }

            // Deduct berries and update placed counts
            int finalCost = GetCost(chosenType, costWater, costPlant, costFire);
            remainingBerries -= finalCost;

            if (chosenType == PomType.WATER) placed.water++;
            else if (chosenType == PomType.PLANT) placed.plant++;
            else if (chosenType == PomType.FIRE) placed.fire++;

            placements[coord] = placed;
        }

        // 6. Convert placements dictionary to Action list
        foreach (var kvp in placements)
        {
            var coord = kvp.Key;
            var counts = kvp.Value;

            if (counts.water > 0 || counts.plant > 0 || counts.fire > 0)
            {
                actions.Add(new DUCT.Action
                {
                    Type = ActionType.Placement,
                    PlaceX = coord.X,
                    PlaceY = coord.Y,
                    PlaceWaterCount = counts.water,
                    PlacePlantCount = counts.plant,
                    PlaceFireCount = counts.fire
                });
            }
        }

        return actions;
    }

    private static int GetCost(PomType type, int costWater, int costPlant, int costFire)
    {
        return type switch
        {
            PomType.WATER => costWater,
            PomType.PLANT => costPlant,
            PomType.FIRE => costFire,
            _ => costWater
        };
    }
}
