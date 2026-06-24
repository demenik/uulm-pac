using PomomonAI.MCTS;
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
        short playerId,
        MatchConfig config,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        if (IsPlayerDisqualified(playerId))
            return false;

        config ??= MatchConfig.Default;
        random ??= Random.Shared;

        int remainingBerries = GetPlayerBerries(playerId);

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
        short playerId,
        MatchConfig config,
        BoardConfig boardConfig,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        if (IsPlayerDisqualified(playerId))
            return false;

        config ??= MatchConfig.Default;
        boardConfig ??= BoardConfig.Default;
        random ??= Random.Shared;

        int remainingBerries = GetPlayerBerries(playerId);
        int waterRouteToll = config.Economy.Cost.WaterRoutes;

        Span<int> myPomIndices = stackalloc int[PomCount];
        int myPomsCount = 0;

        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].OwnerId == playerId && !Poms[i].ActedThisPhase)
                myPomIndices[myPomsCount++] = i;
        }

        if (myPomsCount == 0)
            return false;

        // Shuffle poms
        for (int i = 0; i < myPomsCount; i++)
        {
            int swapIdx = i + random.Next(myPomsCount - i);
            int temp = myPomIndices[i];
            myPomIndices[i] = myPomIndices[swapIdx];
            myPomIndices[swapIdx] = temp;
        }

        for (int pIdx = 0; pIdx < myPomsCount; pIdx++)
        {
            ref var pom = ref Poms[myPomIndices[pIdx]];
            if (
                !boardConfig.GraphEdges.TryGetValue((pom.X, pom.Y), out var neighbors)
                || neighbors.Count == 0
            )
                continue;

            Span<(int x, int y)> validNeighbors = stackalloc (int, int)[neighbors.Count];
            int validCount = 0;

            foreach (var neighbor in neighbors)
            {
                if (!TileTypeMap.TryGetValue((neighbor.x, neighbor.y), out var tileType))
                    continue;

                int maxPoms = 5;
                if (
                    config.Match.MaxPoms != null
                    && config.Match.MaxPoms.TryGetValue(tileType, out var limit)
                )
                    maxPoms = limit;

                int myPomsOnTarget = 0;
                for (int p = 0; p < PomCount; p++)
                {
                    if (Poms[p].OwnerId == playerId && Poms[p].X == neighbor.x && Poms[p].Y == neighbor.y)
                        myPomsOnTarget++;
                }

                if (myPomsOnTarget >= maxPoms)
                    continue;

                bool isWater = WaterRouteMap.Contains(((pom.X, pom.Y), (neighbor.x, neighbor.y)));

                bool routePaid = false;
                if (
                    isWater
                    && WaterRouteIdMap.TryGetValue(
                        ((pom.X, pom.Y), (neighbor.x, neighbor.y)),
                        out int routeId
                    )
                )
                {
                    routePaid = IsWaterRoutePaid(routeId);
                }

                if (isWater && !routePaid && remainingBerries < waterRouteToll)
                    continue;

                validNeighbors[validCount++] = (neighbor.x, neighbor.y);
            }

            if (validCount == 0)
                continue;

            var chosenNeighbor = validNeighbors[random.Next(validCount)];
            bool chosenIsWater = WaterRouteMap.Contains(((pom.X, pom.Y), (chosenNeighbor.x, chosenNeighbor.y)));

            // Calculate max allowed for target
            int chosenMaxPoms = 5;
            if (TileTypeMap.TryGetValue((chosenNeighbor.x, chosenNeighbor.y), out var chosenTileType))
            {
                if (
                    config.Match.MaxPoms != null
                    && config.Match.MaxPoms.TryGetValue(chosenTileType, out var limit)
                )
                    chosenMaxPoms = limit;
            }
            int chosenMyPomsOnTarget = 0;
            for (int p = 0; p < PomCount; p++)
            {
                if (
                    Poms[p].OwnerId == playerId
                    && Poms[p].X == chosenNeighbor.x
                    && Poms[p].Y == chosenNeighbor.y
                )
                    chosenMyPomsOnTarget++;
            }

            int availableCount = 0;
            for (int k = 0; k < PomCount; k++)
            {
                if (
                    Poms[k].OwnerId == playerId
                    && !Poms[k].ActedThisPhase
                    && Poms[k].X == pom.X
                    && Poms[k].Y == pom.Y
                    && Poms[k].Type == pom.Type
                )
                    availableCount++;
            }

            int maxAllowed = Math.Min(availableCount, chosenMaxPoms - chosenMyPomsOnTarget);
            int moveCount = maxAllowed;

            action = new MCTS.Action
            {
                Type = ActionType.Movement,
                MoveFromX = pom.X,
                MoveFromY = pom.Y,
                MovePomType = pom.Type,
                MoveCount = moveCount,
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
        short playerId,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        if (IsPlayerDisqualified(playerId))
            return false;

        random ??= Random.Shared;

        if (PomCount == 0)
            return false;

        var enemies = Enemies;
        int enemyCount = EnemyCount;
        int numPlayers = 1 + enemyCount;
        int matrixSize = TerritoryCount * numPlayers;

        Span<int> playerPomCounts =
            matrixSize <= 16384 ? stackalloc int[matrixSize] : new int[matrixSize];
        playerPomCounts.Clear();

        int GetPlayerIndex(short id)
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
            if (pom.ActedThisPhase)
                continue;

            int pIdx = GetPlayerIndex(pom.OwnerId);
            if (pIdx == -1)
                continue;

            if (TerritoryIndexMap.TryGetValue((pom.X, pom.Y), out int t))
                playerPomCounts[t * numPlayers + pIdx]++;
        }

        Span<(int x, int y, short enemyId)> candidates =
            stackalloc (int, int, short)[TerritoryCount * enemyCount];
        int candidatesCount = 0;

        for (int t = 0; t < TerritoryCount; t++)
        {
            int baseIdx = t * numPlayers;
            if (playerPomCounts[baseIdx] == 0)
                continue;

            for (int e = 0; e < enemyCount; e++)
            {
                if (playerPomCounts[baseIdx + e + 1] > 0)
                {
                    candidates[candidatesCount++] = (Territories[t].X, Territories[t].Y, enemies[e].PlayerId);
                }
            }
        }

        if (candidatesCount == 0)
            return false;

        var chosen = candidates[random.Next(candidatesCount)];
        action = new MCTS.Action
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
}
