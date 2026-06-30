using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tools;

public static partial class ArenaRunner
{
    internal static SimGameState CreateStateFromConfig(
        MatchConfig matchConfig,
        BoardConfig boardConfig
    )
    {
        short player1 = 1;

        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.TerritoryIndexMap.Clear();
        SimGameState.InitializeWaterRoutes(boardConfig.WaterRoutes);
        SimGameState.TotalArenas = 0;

        int terrIdx = 0;
        foreach (var tile in boardConfig.Tiles)
        {
            SimGameState.TileTypeMap[(tile.X, tile.Y)] = tile.Type;
            SimGameState.TerrainTypeMap[(tile.X, tile.Y)] = tile.Terrain;
            if (tile.Type == TileType.ARENA)
                SimGameState.TotalArenas++;

            SimGameState.TerritoryIndexMap[(tile.X, tile.Y)] = terrIdx;
            terrIdx++;
        }

        boardConfig.TileMap.Clear();
        foreach (var tile in boardConfig.Tiles)
            boardConfig.TileMap[(tile.X, tile.Y)] = tile;

        boardConfig.GraphEdges.Clear();
        var directions = new (int dx, int dy)[]
        {
            (1, 0),
            (1, -1),
            (0, -1),
            (-1, 0),
            (-1, 1),
            (0, 1),
        };

        foreach (var coord in boardConfig.TileMap.Keys)
        {
            boardConfig.GraphEdges[coord] = new List<(int x, int y)>();
            foreach (var dir in directions)
            {
                var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                if (boardConfig.TileMap.ContainsKey(neighbor))
                    boardConfig.GraphEdges[coord].Add(neighbor);
            }
        }

        foreach (var route in boardConfig.WaterRoutes)
        {
            if (route.Count < 2)
                continue;
            var start = route[0];
            var end = route[^1];
            var startCord = (start.X, start.Y);
            var endCord = (end.X, end.Y);

            if (
                boardConfig.TileMap.ContainsKey(startCord)
                && boardConfig.TileMap.ContainsKey(endCord)
            )
            {
                if (!boardConfig.GraphEdges.ContainsKey(startCord))
                    boardConfig.GraphEdges[startCord] = new List<(int x, int y)>();
                if (!boardConfig.GraphEdges.ContainsKey(endCord))
                    boardConfig.GraphEdges[endCord] = new List<(int x, int y)>();

                boardConfig.GraphEdges[startCord].Add(endCord);
                boardConfig.GraphEdges[endCord].Add(startCord);
            }
        }

        SimGameState.NeighborMap.Clear();
        foreach (var kvp in boardConfig.GraphEdges)
            SimGameState.NeighborMap[(kvp.Key.x, kvp.Key.y)] = kvp
                .Value.Select(v => (v.x, v.y))
                .ToArray();

        SimGameState.DistToArenaMap.Clear();
        var queue = new Queue<(int x, int y)>();
        foreach (var kvp in SimGameState.TileTypeMap)
        {
            if (kvp.Value == TileType.ARENA)
            {
                queue.Enqueue(kvp.Key);
                SimGameState.DistToArenaMap[kvp.Key] = 0;
            }
        }

        while (queue.Count > 0)
        {
            var curr = queue.Dequeue();
            int currDist = SimGameState.DistToArenaMap[curr];

            if (SimGameState.NeighborMap.TryGetValue(curr, out var neighbors))
            {
                foreach (var n in neighbors)
                {
                    if (!SimGameState.DistToArenaMap.ContainsKey(n))
                    {
                        SimGameState.DistToArenaMap[n] = currDist + 1;
                        queue.Enqueue(n);
                    }
                }
            }
        }

        int maxPlayers = boardConfig.MaxPlayers;
        int maxTerritories = boardConfig.Tiles.Count;
        int maxPoms = 500;

        SimPlayer[] enemies = new SimPlayer[maxPlayers - 1];
        for (int i = 0; i < enemies.Length; i++)
            enemies[i] = new SimPlayer
            {
                PlayerId = (short)(2 + i),
                OwnedBerries = matchConfig.Economy.Start.Berries,
            };

        SimPom[] poms = new SimPom[maxPoms];
        SimTerritory[] territories = new SimTerritory[maxTerritories];

        var state = new SimGameState(enemies, poms, territories)
        {
            EnemyCount = maxPlayers - 1,
            PomCount = 0,
            TerritoryCount = 0,
            Player = new SimPlayer
            {
                PlayerId = player1,
                OwnedBerries = matchConfig.Economy.Start.Berries,
            },
            CurrentPhase = PhaseType.SUPPLY_PHASE,
            CurrentRound = 1,
        };

        int pIndex = 1;
        foreach (var tile in boardConfig.Tiles)
        {
            state.Territories[state.TerritoryCount] = new SimTerritory
            {
                X = tile.X,
                Y = tile.Y,
                TileType = tile.Type,
                OwnerId = -1,
            };
            if (tile.Type == TileType.STARTFIELD)
            {
                if (pIndex <= maxPlayers)
                {
                    state.Territories[state.TerritoryCount].OwnerId = (short)pIndex;
                    pIndex++;
                }
            }
            state.TerritoryCount++;
        }

        SimGameState.ArenaIndices = new int[SimGameState.TotalArenas];
        int arenaArrayIdx = 0;
        for (int i = 0; i < state.TerritoryCount; i++)
        {
            if (state.Territories[i].TileType == TileType.ARENA)
                SimGameState.ArenaIndices[arenaArrayIdx++] = i;
        }

        return state;
    }
}
