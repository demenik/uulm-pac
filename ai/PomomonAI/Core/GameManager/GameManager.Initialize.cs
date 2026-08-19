using PomomonAI.State;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public partial class GameManager
{
    /// <summary>
    /// Initializes the simulation state arrays based on the received configurations.
    /// </summary>
    public void Initialize()
    {
        if (_isInitialized)
            return;

        if (_state.BoardConfig == null || _state.MatchConfig == null)
        {
            Log.Warning(
                "[GameManager] Initialize called but configs are missing. Falling back to defaults."
            );
            SimState = new SimGameState(new SimPlayer[6], new SimPom[500], new SimTerritory[1000]);
            _isInitialized = true;
            return;
        }

        int maxPlayers = _state.BoardConfig.MaxPlayers;
        int maxTerritories = _state.BoardConfig.Tiles.Count;
        int maxPoms = 0;
        foreach (var tile in _state.BoardConfig.Tiles)
        {
            if (_state.MatchConfig.Match.MaxPoms.TryGetValue(tile.Type, out int limit))
                maxPoms += limit;
            else
                maxPoms += 5;
        }

        SimState = new SimGameState(
            new SimPlayer[maxPlayers],
            new SimPom[maxPoms],
            new SimTerritory[maxTerritories]
        );

        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.TerritoryIndexMap.Clear();
        SimGameState.NeighborMap.Clear();
        SimGameState.InitializeWaterRoutes(_state.BoardConfig.WaterRoutes);
        SimGameState.TotalArenas = 0;

        int terrIdx = 0;
        foreach (var tile in _state.BoardConfig.Tiles)
        {
            SimGameState.TileTypeMap[(tile.X, tile.Y)] = tile.Type;
            SimGameState.TerrainTypeMap[(tile.X, tile.Y)] = tile.Terrain;
            if (tile.Type == TileType.ARENA)
                SimGameState.TotalArenas++;

            SimGameState.TerritoryIndexMap[(tile.X, tile.Y)] = terrIdx;
            SimState.Territories[terrIdx] = new SimTerritory
            {
                X = tile.X,
                Y = tile.Y,
                OwnerId = -1,
                TileType = tile.Type
            };
            terrIdx++;
        }
        SimState.TerritoryCount = terrIdx;

        SimGameState.ArenaIndices = new int[SimGameState.TotalArenas];
        int arenaArrayIdx = 0;
        for (int i = 0; i < SimState.TerritoryCount; i++)
            if (SimState.Territories[i].TileType == TileType.ARENA)
                SimGameState.ArenaIndices[arenaArrayIdx++] = i;

        _state.BoardConfig.TileMap.Clear();
        foreach (var tile in _state.BoardConfig.Tiles)
        {
            _state.BoardConfig.TileMap[(tile.X, tile.Y)] = tile;
        }

        _state.BoardConfig.GraphEdges.Clear();
        var directions = new (int dx, int dy)[]
        {
            (1, 0),
            (1, -1),
            (0, -1),
            (-1, 0),
            (-1, 1),
            (0, 1),
        };

        foreach (var coord in _state.BoardConfig.TileMap.Keys)
        {
            _state.BoardConfig.GraphEdges[coord] = new List<(int x, int y)>();
            foreach (var dir in directions)
            {
                var neighbor = (coord.x + dir.dx, coord.y + dir.dy);
                if (_state.BoardConfig.TileMap.ContainsKey(neighbor))
                {
                    _state.BoardConfig.GraphEdges[coord].Add(neighbor);
                }
            }
        }

        foreach (var route in _state.BoardConfig.WaterRoutes)
        {
            if (route.Count < 2) continue;
            var start = route[0];
            var end = route[^1];
            var startCord = (start.X, start.Y);
            var endCord = (end.X, end.Y);

            if (_state.BoardConfig.TileMap.ContainsKey(startCord) && _state.BoardConfig.TileMap.ContainsKey(endCord))
            {
                if (!_state.BoardConfig.GraphEdges.ContainsKey(startCord))
                    _state.BoardConfig.GraphEdges[startCord] = new List<(int x, int y)>();
                if (!_state.BoardConfig.GraphEdges.ContainsKey(endCord))
                    _state.BoardConfig.GraphEdges[endCord] = new List<(int x, int y)>();

                _state.BoardConfig.GraphEdges[startCord].Add(endCord);
                _state.BoardConfig.GraphEdges[endCord].Add(startCord);
            }
        }

        // Initialize NeighborMap AFTER GraphEdges are calculated
        foreach (var kvp in _state.BoardConfig.GraphEdges)
        {
            SimGameState.NeighborMap[(kvp.Key.x, kvp.Key.y)] = kvp.Value.Select(v => (v.x, v.y)).ToArray();
        }

        SimGameState.DistToArenaMap.Clear();
        SimGameState.ClosestArenaMap.Clear();
        var queue = new Queue<((int x, int y) node, (int x, int y) source)>();
        foreach (var kvp in SimGameState.TileTypeMap)
        {
            if (kvp.Value == TileType.ARENA)
            {
                var coord = (kvp.Key.X, kvp.Key.Y);
                queue.Enqueue((coord, coord));
                SimGameState.DistToArenaMap[coord] = 0;
                SimGameState.ClosestArenaMap[coord] = coord;
            }
        }

        while (queue.Count > 0)
        {
            var curr = queue.Dequeue();
            int currDist = SimGameState.DistToArenaMap[curr.node];

            if (SimGameState.NeighborMap.TryGetValue(curr.node, out var neighbors))
            {
                foreach (var n in neighbors)
                {
                    if (!SimGameState.DistToArenaMap.ContainsKey(n))
                    {
                        SimGameState.DistToArenaMap[n] = currDist + 1;
                        SimGameState.ClosestArenaMap[n] = curr.source;
                        queue.Enqueue((n, curr.source));
                    }
                }
            }
        }

        _isInitialized = true;
    }
}
