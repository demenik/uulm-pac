using PomomonServer.Ingame;
using PomomonShared.Models;
using PomomonServer.Network;
using PomomonServer.Services;

namespace PomomonServer.Tests.Ingame;

public class MovementCapacityTests
{
    private readonly Session _session;
    private readonly IngameClass _ingame;
    private readonly MovementPhase _phase;

    public MovementCapacityTests()
    {
        var board = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new()
                {
                    X = 0,
                    Y = 0,
                    Type = TileType.STARTFIELD,
                    Terrain = TerrainType.SAVANNA,
                },
                new()
                {
                    X = 1,
                    Y = 0,
                    Type = TileType.STARTFIELD,
                    Terrain = TerrainType.FOREST,
                },
                new()
                {
                    X = 0,
                    Y = 1,
                    Type = TileType.ARENA,
                    Terrain = TerrainType.GLACIER,
                },
            },
            WaterRoutes = new List<List<Coordinate>>(),
        };

        var matchConfig = MatchConfig.Default;
        matchConfig.Match.MaxPoms[TileType.NORMAL] = 2; // Small limit for testing
        matchConfig.Match.MaxPoms[TileType.STARTFIELD] = 2;

        var validatedBoard = BoardConfigValidator.ParseAndValidate(board.ToJson());
        _session = new Session(Guid.NewGuid(), matchConfig, validatedBoard, 10);
        _ingame = new IngameClass(_session);
        _phase = new MovementPhase(_ingame, _session);
    }

    [Fact]
    public async Task HandleMessageAsync_CapacityExceeded_ThrowsProtocolViolationException()
    {
        // Arrange
        var playerGuid = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId: playerGuid,
            sessionId: _session.Id
        );
        var player = new IngamePlayer(client);

        // Add 2 Poms at (0,0) and 1 Pom at (1,0)
        var pom1 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 0,
            Y = 0,
        };
        var pom2 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 0,
            Y = 0,
        };
        var pom3 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 1,
            Y = 0,
        };

        _ingame.Board.AddPom(pom1);
        _ingame.Board.AddPom(pom2);
        _ingame.Board.AddPom(pom3);

        // Target (1,0) has capacity 2. It currently has 1 Pom.
        // Moving 2 Poms from (0,0) to (1,0) would result in 3 Poms at (1,0), exceeding capacity.
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pom1.PomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
                new()
                {
                    PomId = pom2.PomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
            },
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _phase.HandleMessageAsync(player, moveData)
        );
        Assert.Equal(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_MOVEMENT, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_WithinCapacity_ReturnsTrue()
    {
        // Arrange
        var playerGuid = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId: playerGuid,
            sessionId: _session.Id
        );
        var player = new IngamePlayer(client);

        var pom1 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 0,
            Y = 0,
        };
        _ingame.Board.AddPom(pom1);

        // Target (1,0) has capacity 2. It currently has 0 Poms.
        // Moving 1 Pom from (0,0) to (1,0) is valid.
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pom1.PomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
            },
        };

        // Act
        var result = await _phase.HandleMessageAsync(player, moveData);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task HandleMessageAsync_CapacityNetNeutral_ReturnsTrue()
    {
        // Arrange
        var playerGuid = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId: playerGuid,
            sessionId: _session.Id
        );
        var player = new IngamePlayer(client);

        // (0,0) and (1,0) both have 2 Poms (MAX)
        var pom1 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 0,
            Y = 0,
        };
        var pom2 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 0,
            Y = 0,
        };
        var pom3 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 1,
            Y = 0,
        };
        var pom4 = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = playerGuid,
            Type = PomType.FIRE,
            X = 1,
            Y = 0,
        };

        _ingame.Board.AddPom(pom1);
        _ingame.Board.AddPom(pom2);
        _ingame.Board.AddPom(pom3);
        _ingame.Board.AddPom(pom4);

        // Swap Poms: pom1 moves 0->1, pom3 moves 1->0
        // Net change for both is 0. Should be valid despite being at max capacity.
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pom1.PomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
                new()
                {
                    PomId = pom3.PomId,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 0, Y = 0 },
                },
            },
        };

        // Act
        var result = await _phase.HandleMessageAsync(player, moveData);

        // Assert
        Assert.True(result);
    }
}
