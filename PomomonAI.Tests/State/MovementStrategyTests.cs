using PomomonAI.State;
using PomomonShared.Models;
using PomomonAI.MCTS;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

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
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };

        var (config, board) = CreateConfigs();
        var random = new Random(42);

        bool success = state.TryGetRandomMovementAction(aiId, config, board, random, out var move);

        Assert.False(success);
    }

    [Fact]
    public void GenerateRandomMovementActions_MovesToNeighboringFields()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        short pomId = (short)Random.Shared.Next(1, 10000);
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var (config, board) = CreateConfigs();

        // Setup static TileTypeMap
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
        SimGameState.TileTypeMap[(0, 0)] = TileType.NORMAL;
        SimGameState.TileTypeMap[(1, 0)] = TileType.NORMAL;

        // Force a seed that decides to move the Pom
        var random = new Random(1); // seed 1 works to make a move

        bool success = state.TryGetRandomMovementAction(aiId, config, board, random, out var move);

        Assert.True(success);
        Assert.Equal(0, move.MoveFromX);
        Assert.Equal(1, move.MoveToX);
        Assert.Equal(0, move.MoveToY);
        Assert.False(move.MoveWaterRoute);
    }

    [Fact]
    public void GenerateRandomMovementActions_IgnoresPomsThatAlreadyActed()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        short pomId = (short)Random.Shared.Next(1, 10000);
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER, ActedThisPhase = true };
        state.PomCount = 1;

        var (config, board) = CreateConfigs();

        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
        SimGameState.TileTypeMap[(0, 0)] = TileType.NORMAL;
        SimGameState.TileTypeMap[(1, 0)] = TileType.NORMAL;

        var random = new Random(1);
        bool success = state.TryGetRandomMovementAction(aiId, config, board, random, out var move);

        Assert.False(success);
    }

    [Fact]
    public void GenerateRandomMovementActions_RespectsTargetCapacityLimit()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };

        var pomToMove = (short)Random.Shared.Next(1, 10000);
        state.Poms[0] = new SimPom { PomId = pomToMove, OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };

        // Target territory (1,0) is already full (limit 5)
        for (int i = 1; i <= 5; i++)
        {
            state.Poms[i] = new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = 1, Y = 0, Type = PomType.WATER };
        }
        state.PomCount = 6;
        state.Territories[0] = new SimTerritory { X = 1, Y = 0 };
        state.TerritoryCount = 1;

        var (config, board) = CreateConfigs();
        board.GraphEdges[(1, 0)] = new List<(int, int)>(); // Clear neighbors of (1,0) so blocking Poms cannot move

        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
        SimGameState.TileTypeMap[(0, 0)] = TileType.NORMAL;
        SimGameState.TileTypeMap[(1, 0)] = TileType.NORMAL;

        SimGameState.InitializeWaterRoutes(board.WaterRoutes);

        var random = new Random(1);

        bool foundMove = false;
        for (int i = 0; i < 50; i++)
        {
            if (state.TryGetRandomMovementAction(aiId, config, board, random, out var move) && move.Type == ActionType.Movement)
            {
                if (move.MoveFromX == 0 && move.MoveFromY == 0 && (move.MoveToX != 0 || move.MoveToY != 0))
                {
                    foundMove = true;
                    break;
                }
            }
        }

        // Since (1,0) neighbor is full, no non-stay moves should be generated
        Assert.False(foundMove);
    }

    [Fact]
    public void GenerateRandomMovementActions_RespectsWaterToll()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 1 }; // toll is 2, so cannot afford

        short pomId = (short)Random.Shared.Next(1, 10000);
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 1, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var (config, board) = CreateConfigs();

        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
        SimGameState.TileTypeMap[(1, 0)] = TileType.NORMAL;
        SimGameState.TileTypeMap[(3, 3)] = TileType.NORMAL;

        SimGameState.InitializeWaterRoutes(board.WaterRoutes);

        // Force seed that decides to move
        var random = new Random(1);

        board.GraphEdges[(1, 0)] = new List<(int, int)> { (3, 3) };
        SimGameState.WaterRouteToll = 2;

        bool foundMove = false;
        for (int i = 0; i < 50; i++)
        {
            if (state.TryGetRandomMovementAction(aiId, config, board, random, out var m) && m.Type == ActionType.Movement)
            {
                if (m.MoveToX != 1 || m.MoveToY != 0)
                {
                    foundMove = true;
                    break;
                }
            }
        }
        Assert.False(foundMove); // Cannot afford

        // Now increase berries to 3 (can afford toll)
        state.Player.OwnedBerries = 3;
        bool foundValidMove = false;
        PomomonAI.MCTS.Action validMove = default;
        for (int i = 0; i < 50; i++)
        {
            if (state.TryGetRandomMovementAction(aiId, config, board, random, out validMove) && validMove.Type == ActionType.Movement)
            {
                if (validMove.MoveToX == 3 && validMove.MoveToY == 3)
                {
                    foundValidMove = true;
                    break;
                }
            }
        }

        Assert.True(foundValidMove);
        Assert.Equal(3, validMove.MoveToX);
        Assert.Equal(3, validMove.MoveToY);
        Assert.True(validMove.MoveWaterRoute);
    }

    [Fact]
    public void GenerateRandomMovementActions_IgnoresTollIfAlreadyPaid()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 1 }; // Cannot afford toll

        short pomId = (short)Random.Shared.Next(1, 10000);
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = aiId, X = 1, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var (config, board) = CreateConfigs();

        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
        SimGameState.TileTypeMap[(1, 0)] = TileType.NORMAL;
        SimGameState.TileTypeMap[(3, 3)] = TileType.NORMAL;

        SimGameState.InitializeWaterRoutes(board.WaterRoutes);
        SimGameState.WaterRouteToll = 2;

        // Mark the route as paid
        if (SimGameState.WaterRouteIdMap.TryGetValue(((1, 0), (3, 3)), out int routeId))
        {
            state.MarkWaterRoutePaid(routeId);
        }

        board.GraphEdges[(1, 0)] = new List<(int, int)> { (3, 3) };

        var random = new Random(1);

        bool foundMove = false;
        PomomonAI.MCTS.Action move = default;
        for (int i = 0; i < 50; i++)
        {
            if (state.TryGetRandomMovementAction(aiId, config, board, random, out move) && move.Type == ActionType.Movement)
            {
                if (move.MoveToX == 3 && move.MoveToY == 3)
                {
                    foundMove = true;
                    break;
                }
            }
        }

        Assert.True(foundMove);
        Assert.Equal(3, move.MoveToX);
        Assert.Equal(3, move.MoveToY);
        Assert.True(move.MoveWaterRoute);
    }

    [Fact]
    public void GenerateRandomMovementActions_LargeMatrix_UsesHeapAllocationFallback()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        short pomId = (short)Random.Shared.Next(1, 10000);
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
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
        SimGameState.TileTypeMap[(0, 0)] = TileType.NORMAL;
        SimGameState.TileTypeMap[(1, 0)] = TileType.NORMAL;

        var random = new Random(1);
        bool foundMove = false;
        PomomonAI.MCTS.Action move = default;
        for (int i = 0; i < 50; i++)
        {
            if (state.TryGetRandomMovementAction(aiId, config, board, random, out move) && move.Type == ActionType.Movement)
            {
                foundMove = true;
                break;
            }
        }

        Assert.True(foundMove);
        Assert.Equal(0, move.MoveFromX);
        Assert.Equal(1, move.MoveToX);
        Assert.Equal(0, move.MoveToY);
        Assert.False(move.MoveWaterRoute);
    }
}
