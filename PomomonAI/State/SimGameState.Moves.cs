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
        random ??= Random.Shared;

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

        if (remainingBerries < minCost)
            return actions;

        // Get map dimensions for 2D arrays
        int maxX = TileTypeMap.GetLength(0);
        int maxY = TileTypeMap.GetLength(1);

        // 4. Track placements by coordinate using 2D arrays (O(1) lookups, zero dictionary overhead)
        int[,] placedWater = new int[maxX, maxY];
        int[,] placedPlant = new int[maxX, maxY];
        int[,] placedFire = new int[maxX, maxY];

        // Pre-calculate initial Poms per territory owned by player (O(P) instead of O(T*P))
        int[,] currentPomsCount = new int[maxX, maxY];
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId)
            {
                currentPomsCount[Poms[i].X, Poms[i].Y]++;
            }
        }

        // 5. Build list of active territories (those that are not at their maximum capacity limit)
        var activeTerritories = new List<SimTerritory>(ownedTerritories);

        while (activeTerritories.Count > 0 && remainingBerries >= minCost)
        {
            // Pick a random territory
            int idx = random.Next(activeTerritories.Count);
            var t = activeTerritories[idx];

            // Get max capacity limit for this tile type
            var tileType = TileTypeMap[t.X, t.Y];
            int maxPoms = 5;
            if (config.Match.MaxPoms != null && config.Match.MaxPoms.TryGetValue(tileType, out var limit))
            {
                maxPoms = limit;
            }

            int current = currentPomsCount[t.X, t.Y];
            int total = current + placedWater[t.X, t.Y] + placedPlant[t.X, t.Y] + placedFire[t.X, t.Y];

            if (total >= maxPoms)
            {
                // Swap-and-Pop to remove in O(1)
                int lastIdx = activeTerritories.Count - 1;
                activeTerritories[idx] = activeTerritories[lastIdx];
                activeTerritories.RemoveAt(lastIdx);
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
                // Can't afford anything on this territory anymore. Swap-and-Pop in O(1)
                int lastIdx = activeTerritories.Count - 1;
                activeTerritories[idx] = activeTerritories[lastIdx];
                activeTerritories.RemoveAt(lastIdx);
                continue;
            }

            // Deduct berries and update placed counts
            int finalCost = GetCost(chosenType, costWater, costPlant, costFire);
            remainingBerries -= finalCost;

            if (chosenType == PomType.WATER) placedWater[t.X, t.Y]++;
            else if (chosenType == PomType.PLANT) placedPlant[t.X, t.Y]++;
            else if (chosenType == PomType.FIRE) placedFire[t.X, t.Y]++;
        }

        // 6. Convert placements from 2D arrays to Action list (O(T) instead of dictionary iteration)
        foreach (var t in ownedTerritories)
        {
            int w = placedWater[t.X, t.Y];
            int p = placedPlant[t.X, t.Y];
            int f = placedFire[t.X, t.Y];

            if (w > 0 || p > 0 || f > 0)
            {
                actions.Add(new DUCT.Action
                {
                    Type = ActionType.Placement,
                    PlaceX = t.X,
                    PlaceY = t.Y,
                    PlaceWaterCount = w,
                    PlacePlantCount = p,
                    PlaceFireCount = f
                });
            }
        }

        return actions;
    }

    /// <summary>
    /// Generates a random list of valid movement actions for the given player.
    /// Selects Poms randomly and moves them to neighboring territories, respecting limits and water route tolls.
    /// </summary>
    public readonly List<MoveEntry> GenerateRandomMovementActions(
        Guid playerId,
        MatchConfig config,
        BoardConfig boardConfig,
        Random random
    )
    {
        config ??= MatchConfig.Default;
        boardConfig ??= BoardConfig.Default;
        random ??= Random.Shared;

        var moves = new List<MoveEntry>();

        int maxX = TileTypeMap.GetLength(0);
        int maxY = TileTypeMap.GetLength(1);

        if (maxX == 0 || maxY == 0)
            return moves;

        // 1. Check if the player owns any Poms and calculate max neighbors (O(P) scan, no heap allocation)
        bool hasPoms = false;
        int maxNeighbors = 16;
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId)
            {
                hasPoms = true;
                if (boardConfig.GraphEdges.TryGetValue((Poms[i].X, Poms[i].Y), out var neighbors))
                {
                    if (neighbors.Count > maxNeighbors)
                    {
                        maxNeighbors = neighbors.Count;
                    }
                }
            }
        }

        if (!hasPoms)
            return moves;

        // 2. Get player's berry count (for water tolls)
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

        int numTiles = maxX * maxY;
        int matrixSize = numTiles * numTiles;

        // 3. Water route lookup (for fast toll checks) using a flat connectivity matrix on the stack/heap
        Span<bool> isWaterRoute = matrixSize <= 16384 ? stackalloc bool[matrixSize] : new bool[matrixSize];
        isWaterRoute.Clear();

        if (boardConfig.WaterRoutes != null)
        {
            foreach (var route in boardConfig.WaterRoutes)
            {
                if (route.Count < 2) continue;
                int startX = route[0].X;
                int startY = route[0].Y;
                int endX = route[^1].X;
                int endY = route[^1].Y;

                if (startX >= 0 && startX < maxX && startY >= 0 && startY < maxY &&
                    endX >= 0 && endX < maxX && endY >= 0 && endY < maxY)
                {
                    int startIdx = startY * maxX + startX;
                    int endIdx = endY * maxX + endX;
                    isWaterRoute[startIdx * numTiles + endIdx] = true;
                    isWaterRoute[endIdx * numTiles + startIdx] = true;
                }
            }
        }

        int waterRouteToll = config.Economy.Cost.WaterRoutes;

        // 4. Track paid water routes (fromIdx, toIdx) using a flat connectivity matrix on the stack/heap
        Span<bool> paidWaterRoutes = matrixSize <= 16384 ? stackalloc bool[matrixSize] : new bool[matrixSize];
        paidWaterRoutes.Clear();

        // 5. Track current Poms per territory for the player using a 2D array
        int[,] territoryCounts = new int[maxX, maxY];
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId)
            {
                territoryCounts[Poms[i].X, Poms[i].Y]++;
            }
        }

        // Buffer on stack for valid neighbors to avoid allocation inside the loop
        Span<(int x, int y)> validNeighbors = stackalloc (int x, int y)[maxNeighbors];

        // 6. Iterate through player's Poms and randomly decide moves
        for (int i = 0; i < PomCount; i++)
        {
            var pom = Poms[i];
            if (pom.OwnerId != playerId)
                continue;

            // 50% chance to move
            if (random.NextDouble() >= 0.5)
                continue;

            var currentCoord = (pom.X, pom.Y);

            // Get neighbors
            if (!boardConfig.GraphEdges.TryGetValue(currentCoord, out var neighbors) || neighbors.Count == 0)
                continue;

            int currentIdx = pom.Y * maxX + pom.X;

            // Filter valid neighbors
            int validNeighborsCount = 0;
            foreach (var neighbor in neighbors)
            {
                // Check limit in target territory
                var tileType = TileTypeMap[neighbor.x, neighbor.y];
                int maxPoms = 5;
                if (config.Match.MaxPoms != null && config.Match.MaxPoms.TryGetValue(tileType, out var limit))
                {
                    maxPoms = limit;
                }

                int targetCount = territoryCounts[neighbor.x, neighbor.y];
                if (targetCount >= maxPoms)
                    continue; // target is full

                // Check water route toll
                int neighborIdx = neighbor.y * maxX + neighbor.x;
                bool isWater = isWaterRoute[currentIdx * numTiles + neighborIdx];

                if (isWater)
                {
                    bool alreadyPaid = paidWaterRoutes[currentIdx * numTiles + neighborIdx];
                    if (!alreadyPaid && remainingBerries < waterRouteToll)
                    {
                        continue; // can't afford toll
                    }
                }

                validNeighbors[validNeighborsCount++] = (neighbor.x, neighbor.y);
            }

            if (validNeighborsCount == 0)
                continue;

            // Choose a random neighbor
            var chosenNeighbor = validNeighbors[random.Next(validNeighborsCount)];
            int chosenIdx = chosenNeighbor.y * maxX + chosenNeighbor.x;

            // Pay toll if it's water route and not paid yet
            bool chosenIsWater = isWaterRoute[currentIdx * numTiles + chosenIdx];

            if (chosenIsWater)
            {
                if (!paidWaterRoutes[currentIdx * numTiles + chosenIdx])
                {
                    remainingBerries -= waterRouteToll;
                    paidWaterRoutes[currentIdx * numTiles + chosenIdx] = true;
                }
            }

            // Apply move tracking
            territoryCounts[pom.X, pom.Y]--;
            territoryCounts[chosenNeighbor.x, chosenNeighbor.y]++;

            moves.Add(new MoveEntry
            {
                PomId = pom.PomId,
                From = new Coordinate { X = pom.X, Y = pom.Y },
                To = new Coordinate { X = chosenNeighbor.x, Y = chosenNeighbor.y },
                WaterRoute = chosenIsWater
            });
        }

        return moves;
    }

    /// <summary>
    /// Generates a list of fight actions for the player.
    /// Initiates attacks on enemy players on tiles where we have at least one Pom and the enemy has at least one Pom.
    /// </summary>
    public readonly List<FightRequestEntry> GenerateRandomFightActions(
        Guid playerId,
        Random random
    )
    {
        random ??= Random.Shared;
        var attacks = new List<FightRequestEntry>();

        if (PomCount == 0)
            return attacks;

        int maxX = TileTypeMap.GetLength(0);
        int maxY = TileTypeMap.GetLength(1);

        if (maxX == 0 || maxY == 0)
            return attacks;

        var enemies = Enemies;
        int enemyCount = EnemyCount;
        int numPlayers = 1 + enemyCount;
        int matrixSize = maxX * maxY * numPlayers;

        Span<int> playerPomCounts = matrixSize <= 16384 ? stackalloc int[matrixSize] : new int[matrixSize];
        playerPomCounts.Clear();

        int GetPlayerIndex(Guid id)
        {
            if (id == playerId) return 0;
            for (int i = 0; i < enemyCount; i++)
            {
                if (enemies[i].PlayerId == id) return i + 1;
            }
            return -1;
        }

        // 1. Populate counts of Poms per territory for each player
        for (int i = 0; i < PomCount; i++)
        {
            var pom = Poms[i];
            int pIdx = GetPlayerIndex(pom.OwnerId);
            if (pIdx == -1) continue;

            if (pom.X >= 0 && pom.X < maxX && pom.Y >= 0 && pom.Y < maxY)
            {
                playerPomCounts[(pom.Y * maxX + pom.X) * numPlayers + pIdx]++;
            }
        }

        Span<Guid> candidates = stackalloc Guid[enemyCount];

        // 2. Iterate through each territory to see if we can declare an attack
        for (int y = 0; y < maxY; y++)
        {
            for (int x = 0; x < maxX; x++)
            {
                int baseIdx = (y * maxX + x) * numPlayers;
                int myCount = playerPomCounts[baseIdx];
                if (myCount == 0)
                    continue; // We have no troops here to attack with

                int candidatesCount = 0;
                for (int e = 0; e < enemyCount; e++)
                {
                    int enemyCountVal = playerPomCounts[baseIdx + e + 1];
                    if (enemyCountVal > 0)
                    {
                        candidates[candidatesCount++] = enemies[e].PlayerId;
                    }
                }

                if (candidatesCount > 0)
                {
                    // Select a random candidate to attack
                    Guid chosenEnemy = candidates[random.Next(candidatesCount)];

                    attacks.Add(new FightRequestEntry
                    {
                        Target = chosenEnemy,
                        X = x,
                        Y = y
                    });
                }
            }
        }

        return attacks;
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
