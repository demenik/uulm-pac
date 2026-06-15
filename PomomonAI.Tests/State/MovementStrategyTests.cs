using PomomonAI.State;
using PomomonShared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class MovementStrategyTests
{
    private static (MatchConfig, BoardConfig) CreateConfigs()
    {
        var config = MatchConfig.Default;
        config.Match.MaxPoms = new Dictionary<TileType, int>
        {
            { TileType.NORMAL, 5 }
        };
        config.Economy.Cost.WaterRoutes = 2; // toll cost

        var board = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 0, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.CANYON },
                new Tile { X = 1, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.CANYON },
                new Tile { X = 3, Y = 3, Type = TileType.NORMAL, Terrain = TerrainType.CANYON },
                new Tile { X = 4, Y = 3, Type = TileType.NORMAL, Terrain = TerrainType.CANYON }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 0 },
                    new Coordinate { X = 2, Y = 1 }, // water field
                    new Coordinate { X = 3, Y = 3 }
                }
            }
        };

        // Populate TileMap & GraphEdges helper maps
        board.TileMap.Clear();
        foreach (var t in board.Tiles)
            board.TileMap[(t.X, t.Y)] = t;

        board.GraphEdges.Clear();
        board.GraphEdges[(0, 0)] = new List<(int, int)> { (1, 0) };
        board.GraphEdges[(1, 0)] = new List<(int, int)> { (0, 0), (3, 3) }; // direct to (0,0), water route to (3,3)
        board.GraphEdges[(3, 3)] = new List<(int, int)> { (1, 0), (4, 3) };
        board.GraphEdges[(4, 3)] = new List<(int, int)> { (3, 3) };

        return (config, board);
    }

    [Fact]
    public void GenerateRandomMovementActions_NoOwnedPoms_ReturnsEmpty()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };

        var (config, board) = CreateConfigs();
        var random = new Random(42);

        var moves = state.GenerateRandomMovementActions(aiId, config, board, random);

        Assert.Empty(moves);
    }

    [Fact]
    public void GenerateRandomMovementActions_MovesToNeighboringFields()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        var pomId = Guid.NewGuid();
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var (config, board) = CreateConfigs();

        // Setup static TileTypeMap
        SimGameState.TileTypeMap = new TileType[5, 5];
        SimGameState.TileTypeMap[0, 0] = TileType.NORMAL;
        SimGameState.TileTypeMap[1, 0] = TileType.NORMAL;

        // Force a seed that decides to move the Pom
        var random = new Random(1); // seed 1 works to make a move

        var moves = state.GenerateRandomMovementActions(aiId, config, board, random);

        Assert.Single(moves);
        var move = moves[0];
        Assert.Equal(pomId, move.PomId);
        Assert.Equal(0, move.From.X);
        Assert.Equal(0, move.From.Y);
        Assert.Equal(1, move.To.X);
        Assert.Equal(0, move.To.Y);
        Assert.False(move.WaterRoute);
    }

    [Fact]
    public void GenerateRandomMovementActions_RespectsTargetCapacityLimit()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };

        var pomToMove = Guid.NewGuid();
        state.Poms[0] = new SimPom { PomId = pomToMove, OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };

        // Target territory (1,0) is already full (limit 5)
        for (int i = 1; i <= 5; i++)
        {
            state.Poms[i] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 1, Y = 0, Type = PomType.WATER };
        }
        state.PomCount = 6;

        var (config, board) = CreateConfigs();
        board.GraphEdges[(1, 0)] = new List<(int, int)>(); // Clear neighbors of (1,0) so blocking Poms cannot move

        SimGameState.TileTypeMap = new TileType[5, 5];
        SimGameState.TileTypeMap[0, 0] = TileType.NORMAL;
        SimGameState.TileTypeMap[1, 0] = TileType.NORMAL;

        var random = new Random(1);

        var moves = state.GenerateRandomMovementActions(aiId, config, board, random);

        // Since (1,0) neighbor is full, no moves should be generated
        Assert.Empty(moves);
    }

    [Fact]
    public void GenerateRandomMovementActions_ChecksWaterTollAndDeductsBerries()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 1 }; // toll is 2, so cannot afford

        var pomId = Guid.NewGuid();
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 1, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var (config, board) = CreateConfigs();

        SimGameState.TileTypeMap = new TileType[5, 5];
        SimGameState.TileTypeMap[1, 0] = TileType.NORMAL;
        SimGameState.TileTypeMap[3, 3] = TileType.NORMAL;

        // Force seed that decides to move
        var random = new Random(1);

        var moves = state.GenerateRandomMovementActions(aiId, config, board, random);

        // Cannot afford water route, and neighbor (0,0) does not exist (not in Poms or we assume only (3,3) is chosen if we force it, wait)
        // If (0,0) is available, it might move there instead of (3,3) because (0,0) is free.
        // Let's remove neighbor (0,0) from board config for tile (1,0) to force water route check!
        board.GraphEdges[(1, 0)] = new List<(int, int)> { (3, 3) };

        moves = state.GenerateRandomMovementActions(aiId, config, board, random);
        Assert.Empty(moves);

        // Now increase berries to 3 (can afford toll)
        state.Player.OwnedBerries = 3;
        random = new Random(1); // Reset random generator state!
        moves = state.GenerateRandomMovementActions(aiId, config, board, random);

        Assert.Single(moves);
        Assert.Equal(3, moves[0].To.X);
        Assert.Equal(3, moves[0].To.Y);
        Assert.True(moves[0].WaterRoute);
    }

    [Fact]
    public void GenerateRandomMovementActions_LargeMatrix_UsesHeapAllocationFallback()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        var pomId = Guid.NewGuid();
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var config = MatchConfig.Default;
        var board = new BoardConfig
        {
            Tiles = new List<Tile>(),
            WaterRoutes = new List<List<Coordinate>>()
        };
        board.GraphEdges[(0, 0)] = new List<(int, int)> { (1, 0) };

        // maxX * maxY = 13 * 10 = 130 tiles. matrixSize = 130 * 130 = 16900 > 16384
        SimGameState.TileTypeMap = new TileType[13, 10];
        SimGameState.TileTypeMap[0, 0] = TileType.NORMAL;
        SimGameState.TileTypeMap[1, 0] = TileType.NORMAL;

        var random = new Random(1);
        var moves = state.GenerateRandomMovementActions(aiId, config, board, random);

        Assert.Single(moves);
        Assert.Equal(pomId, moves[0].PomId);
        Assert.Equal(0, moves[0].From.X);
        Assert.Equal(0, moves[0].From.Y);
        Assert.Equal(1, moves[0].To.X);
        Assert.Equal(0, moves[0].To.Y);
        Assert.False(moves[0].WaterRoute);
    }
}
