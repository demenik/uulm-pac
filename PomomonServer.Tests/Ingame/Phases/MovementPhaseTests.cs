using PomomonServer.Ingame;
using PomomonServer.Models;
using PomomonServer.Network;
using PomomonServer.Services;

namespace PomomonServer.Tests.Ingame;

public class MovementPhaseTests
{
    private readonly Session _session;
    private readonly IngameClass _ingame;
    private readonly PhaseTester<MovementPhase> _phaseTester;
    private MovementPhase _phase => _phaseTester.Phase;

    public MovementPhaseTests()
    {
        var board = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new() { X = 0, Y = 0, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA },
                new() { X = 1, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.FOREST },
                new() { X = 3, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER },
                new() { X = 0, Y = 1, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA }, // Connects (0,0) and (0,5) path
                new() { X = 0, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                new() { X = 0, Y = 3, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                new() { X = 0, Y = 4, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                new() { X = 0, Y = 5, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA },
                new() { X = 4, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA }, // Connects (3,0) and (5,0)
                new() { X = 5, Y = 0, Type = TileType.ARENA, Terrain = TerrainType.SAVANNA }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new()
                {
                    new() { X = 1, Y = 0 },
                    new() { X = 2, Y = 0 },
                    new() { X = 3, Y = 0 }
                }
            }
        };

        // Re-validate to build GraphEdges
        var validatedBoard = BoardConfigValidator.ParseAndValidate(board.ToJson());
        _session = new Session(Guid.NewGuid(), MatchConfig.Default, validatedBoard, 10);
        _ingame = new IngameClass(_session);
        _phaseTester = new PhaseTester<MovementPhase>(new MovementPhase(_ingame, _session));
    }

    [Fact]
    public async Task HandleMessageAsync_ValidAdjacentMove_ReturnsTrue()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        var player = new IngamePlayer(client);
        var pomId = Guid.NewGuid();

        // Add Pom to board
        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = client.PlayerId,
            X = 0,
            Y = 0,
            Type = PomType.FIRE
        });

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                // (0,0) and (1,0) are direct neighbors
                new() { PomId = pomId, From = new Coordinate { X = 0, Y = 0 }, To = new Coordinate { X = 1, Y = 0 } }
            }
        };

        // Act
        var result = await _phase.HandleMessageAsync(player, moveData);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task HandleMessageAsync_ValidWaterRouteMove_ReturnsTrue()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        var player = new IngamePlayer(client);
        var pomId = Guid.NewGuid();

        // Add Pom to board
        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = client.PlayerId,
            X = 1,
            Y = 0,
            Type = PomType.WATER
        });

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                // (1,0) and (3,0) are connected via water route (1,0)->(2,0)->(3,0)
                new() { PomId = pomId, From = new Coordinate { X = 1, Y = 0 }, To = new Coordinate { X = 3, Y = 0 }, WaterRoute = true }
            }
        };

        // Act
        var result = await _phase.HandleMessageAsync(player, moveData);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task HandleMessageAsync_InvalidNonAdjacentMove_ThrowsProtocolViolationException()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        var player = new IngamePlayer(client);
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                // (0,0) and (3,0) are NOT neighbors
                new() { PomId = Guid.NewGuid(), From = new Coordinate { X = 0, Y = 0 }, To = new Coordinate { X = 3, Y = 0 } }
            }
        };

        // Act & Assert
        await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData));
    }

    [Fact]
    public async Task HandleMessageAsync_ValidMove_StoresDeferredAction()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id, name: "P1");
        var player = new IngamePlayer(client);
        var pomId = Guid.NewGuid();

        // Add Pom to board
        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = client.PlayerId,
            X = 0,
            Y = 0,
            Type = PomType.FIRE
        });

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new() { PomId = pomId, From = new Coordinate { X = 0, Y = 0 }, To = new Coordinate { X = 1, Y = 0 } }
            }
        };

        // Act
        await _phase.HandleMessageAsync(player, moveData);

        // Assert
        Assert.Equal(1, _phaseTester.GetDeferredActionCount(player.Client.PlayerId));
    }
}
