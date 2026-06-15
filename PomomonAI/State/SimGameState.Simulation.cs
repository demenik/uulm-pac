using PomomonAI.DUCT;
using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    private const double PreferredTerrainProbability = 0.7;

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
        Guid playerId,
        MatchConfig config,
        Random random,
        out DUCT.Action action
    )
    {
        action = default;
        config ??= MatchConfig.Default;
        random ??= Random.Shared;

        int remainingBerries = GetPlayerBerries(playerId);

        int costWater = config.Poms.TryGetValue(PomType.WATER, out var wStats) ? wStats.Cost : 2;
        int costPlant = config.Poms.TryGetValue(PomType.PLANT, out var pStats) ? pStats.Cost : 3;
        int costFire = config.Poms.TryGetValue(PomType.FIRE, out var fStats) ? fStats.Cost : 4;
        if (costWater <= 0)
            costWater = 2;
        if (costPlant <= 0)
            costPlant = 3;
        if (costFire <= 0)
            costFire = 4;

        int minCost = Math.Min(costWater, Math.Min(costPlant, costFire));
        if (remainingBerries < minCost)
            return false;

        var owned = new List<SimTerritory>();
        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId == playerId)
                owned.Add(Territories[i]);
        }

        if (owned.Count == 0)
            return false;

        int maxX = TileTypeMap.GetLength(0);
        int maxY = TileTypeMap.GetLength(1);

        int[,] currentPomsCount = new int[maxX, maxY];
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId)
                currentPomsCount[Poms[i].X, Poms[i].Y]++;
        }

        // Shuffle owned territories
        for (int i = 0; i < owned.Count; i++)
        {
            int swapIdx = i + random.Next(owned.Count - i);
            var temp = owned[i];
            owned[i] = owned[swapIdx];
            owned[swapIdx] = temp;
        }

        Span<PomType> affordableTypes = stackalloc PomType[3];

        foreach (var t in owned)
        {
            var tileType = TileTypeMap[t.X, t.Y];
            int maxPoms = 5;
            if (
                config.Match.MaxPoms != null
                && config.Match.MaxPoms.TryGetValue(tileType, out var limit)
            )
                maxPoms = limit;

            if (currentPomsCount[t.X, t.Y] >= maxPoms)
                continue;

            int affordableCount = 0;
            if (remainingBerries >= costWater)
                affordableTypes[affordableCount++] = PomType.WATER;
            if (remainingBerries >= costPlant)
                affordableTypes[affordableCount++] = PomType.PLANT;
            if (remainingBerries >= costFire)
                affordableTypes[affordableCount++] = PomType.FIRE;

            if (affordableCount == 0)
                continue;

            PomType chosenType = affordableTypes[random.Next(affordableCount)];

            // Terrain preferences
            var terrain = TerrainTypeMap[t.X, t.Y];
            var preferredTypes =
                (int)terrain >= 0 && (int)terrain < TerrainPrefs.Length
                    ? TerrainPrefs[(int)terrain]
                    : Array.Empty<PomType>();

            if (preferredTypes.Length > 0 && random.NextDouble() < PreferredTerrainProbability)
            {
                int preferredIdx = random.Next(preferredTypes.Length);
                var candidate = preferredTypes[preferredIdx];
                int cost = GetCost(candidate, costWater, costPlant, costFire);

                if (remainingBerries >= cost)
                {
                    chosenType = candidate;
                }
                else if (preferredTypes.Length > 1)
                {
                    var otherCandidate = preferredTypes[1 - preferredIdx];
                    int otherCost = GetCost(otherCandidate, costWater, costPlant, costFire);
                    if (remainingBerries >= otherCost)
                    {
                        chosenType = otherCandidate;
                    }
                }
            }

            int costChosen = GetCost(chosenType, costWater, costPlant, costFire);
            int maxPomsForTile = maxPoms - currentPomsCount[t.X, t.Y];
            int maxAffordable = remainingBerries / costChosen;
            int maxToPlace = Math.Min(maxPomsForTile, maxAffordable);

            int placeCount = maxToPlace > 1 ? random.Next(1, maxToPlace + 1) : 1;

            action = new DUCT.Action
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

    /// <summary>
    /// Attempts to generate a single random valid movement action for the given player.
    /// Selects a random Pom owned by the player and tries to move it to a random valid neighbor, respecting territory limits and water route tolls.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player taking the action.</param>
    /// <param name="config">The match configuration containing cost limits.</param>
    /// <param name="boardConfig">The board configuration containing neighbor connections.</param>
    /// <param name="random">The random number generator to use.</param>
    /// <param name="action">The generated movement action, if successful.</param>
    /// <returns>True if a valid movement action was generated, false otherwise.</returns>
    public readonly bool TryGetRandomMovementAction(
        Guid playerId,
        MatchConfig config,
        BoardConfig boardConfig,
        Random random,
        out DUCT.Action action
    )
    {
        action = default;
        config ??= MatchConfig.Default;
        boardConfig ??= BoardConfig.Default;
        random ??= Random.Shared;

        int maxX = TileTypeMap.GetLength(0);
        int maxY = TileTypeMap.GetLength(1);
        if (maxX == 0 || maxY == 0)
            return false;

        int remainingBerries = GetPlayerBerries(playerId);
        int numTiles = maxX * maxY;

        if (WaterRouteMap.GetLength(0) != numTiles)
        {
            InitializeWaterRoutes(maxX, maxY, boardConfig.WaterRoutes);
        }
        int waterRouteToll = config.Economy.Cost.WaterRoutes;

        int[,] territoryCounts = new int[maxX, maxY];
        var myPoms = new List<SimPom>();
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId)
            {
                territoryCounts[Poms[i].X, Poms[i].Y]++;
                myPoms.Add(Poms[i]);
            }
        }

        if (myPoms.Count == 0)
            return false;

        // Shuffle poms
        for (int i = 0; i < myPoms.Count; i++)
        {
            int swapIdx = i + random.Next(myPoms.Count - i);
            var temp = myPoms[i];
            myPoms[i] = myPoms[swapIdx];
            myPoms[swapIdx] = temp;
        }

        foreach (var pom in myPoms)
        {
            if (
                !boardConfig.GraphEdges.TryGetValue((pom.X, pom.Y), out var neighbors)
                || neighbors.Count == 0
            )
                continue;

            int currentIdx = pom.Y * maxX + pom.X;
            var validNeighbors = new List<(int x, int y)>();

            foreach (var neighbor in neighbors)
            {
                var tileType = TileTypeMap[neighbor.x, neighbor.y];
                int maxPoms = 5;
                if (
                    config.Match.MaxPoms != null
                    && config.Match.MaxPoms.TryGetValue(tileType, out var limit)
                )
                    maxPoms = limit;

                if (territoryCounts[neighbor.x, neighbor.y] >= maxPoms)
                    continue;

                int neighborIdx = neighbor.y * maxX + neighbor.x;
                bool isWater = WaterRouteMap[currentIdx, neighborIdx];

                if (isWater && remainingBerries < waterRouteToll)
                    continue;

                validNeighbors.Add((neighbor.x, neighbor.y));
            }

            if (validNeighbors.Count == 0)
                continue;

            var chosenNeighbor = validNeighbors[random.Next(validNeighbors.Count)];
            int chosenIdx = chosenNeighbor.y * maxX + chosenNeighbor.x;
            bool chosenIsWater = WaterRouteMap[currentIdx, chosenIdx];

            action = new DUCT.Action
            {
                Type = ActionType.Movement,
                MovePomId = pom.PomId,
                MoveToX = chosenNeighbor.x,
                MoveToY = chosenNeighbor.y,
                MoveWaterRoute = chosenIsWater,
            };
            return true;
        }

        return false;
    }

    /// <summary>
    /// Attempts to generate a single random valid fight action for the given player.
    /// Selects a random territory where the player has at least one Pom and an enemy has at least one Pom, and initiates a battle against a randomly chosen enemy.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player taking the action.</param>
    /// <param name="random">The random number generator to use.</param>
    /// <param name="action">The generated fight action, if successful.</param>
    /// <returns>True if a valid fight action was generated, false otherwise.</returns>
    public readonly bool TryGetRandomFightAction(
        Guid playerId,
        Random random,
        out DUCT.Action action
    )
    {
        action = default;
        random ??= Random.Shared;

        int maxX = TileTypeMap.GetLength(0);
        int maxY = TileTypeMap.GetLength(1);
        if (maxX == 0 || maxY == 0 || PomCount == 0)
            return false;

        var enemies = Enemies;
        int enemyCount = EnemyCount;
        int numPlayers = 1 + enemyCount;
        int matrixSize = maxX * maxY * numPlayers;

        Span<int> playerPomCounts =
            matrixSize <= 16384 ? stackalloc int[matrixSize] : new int[matrixSize];
        playerPomCounts.Clear();

        int GetPlayerIndex(Guid id)
        {
            if (id == playerId)
                return 0;
            for (int i = 0; i < enemyCount; i++)
            {
                if (enemies[i].PlayerId == id)
                    return i + 1;
            }
            return -1;
        }

        for (int i = 0; i < PomCount; i++)
        {
            var pom = Poms[i];
            int pIdx = GetPlayerIndex(pom.OwnerId);
            if (pIdx == -1)
                continue;

            if (pom.X >= 0 && pom.X < maxX && pom.Y >= 0 && pom.Y < maxY)
            {
                playerPomCounts[(pom.Y * maxX + pom.X) * numPlayers + pIdx]++;
            }
        }

        var candidates = new List<(int x, int y, Guid enemyId)>();

        for (int y = 0; y < maxY; y++)
        {
            for (int x = 0; x < maxX; x++)
            {
                int baseIdx = (y * maxX + x) * numPlayers;
                if (playerPomCounts[baseIdx] == 0)
                    continue;

                for (int e = 0; e < enemyCount; e++)
                {
                    if (playerPomCounts[baseIdx + e + 1] > 0)
                    {
                        candidates.Add((x, y, enemies[e].PlayerId));
                    }
                }
            }
        }

        if (candidates.Count == 0)
            return false;

        var chosen = candidates[random.Next(candidates.Count)];
        action = new DUCT.Action
        {
            Type = ActionType.Fighting,
            FightTargetId = chosen.enemyId,
            FightX = chosen.x,
            FightY = chosen.y,
        };
        return true;
    }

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

    private readonly int GetPlayerBerries(Guid playerId)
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
}
