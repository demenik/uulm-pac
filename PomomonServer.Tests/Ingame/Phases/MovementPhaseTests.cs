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

    private async Task<IngamePlayer> SetupRegisteredPlayerAsync(string name = "P1")
    {
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id, name: name);
        await _session.AddPlayerAsync(client);

        // This is a bit hacky because we don't want to trigger the full HandleGameStarted logic multiple times
        // but we need the player in _ingamePlayers.
        var participantsField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var playersMap = (System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>)
            participantsField!.GetValue(_ingame)!;

        var player = new IngamePlayer(client);
        playersMap.TryAdd(client.PlayerId, player);
        return player;
    }

    [Fact]
    public async Task HandleMessageAsync_ValidAdjacentMove_ReturnsTrue()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 0,
                Y = 0,
                Type = PomType.FIRE,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                // (0,0) and (1,0) are direct neighbors
                new()
                {
                    PomId = pomId,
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
    public async Task HandleMessageAsync_ValidWaterRouteMove_DeductsBerries()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        player.Berries = 10;
        int expectedBerries = 10 - _session.MatchConfig.Economy.Cost.WaterRoutes;
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 1,
                Y = 0,
                Type = PomType.WATER,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = true,
                },
            },
        };

        // Act
        await _phase.HandleMessageAsync(player, moveData);
        await _phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(expectedBerries, player.Berries);
        Assert.Contains(((1, 0), (3, 0)), player.PaidWaterRoutes);
    }

    [Fact]
    public async Task HandleMessageAsync_SameWaterRouteMoveTwice_DeductsBerriesOnce()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        player.Berries = 10;
        int cost = _session.MatchConfig.Economy.Cost.WaterRoutes;
        var pomId1 = Guid.NewGuid();
        var pomId2 = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId1,
                OwnerId = player.Client.PlayerId,
                X = 1,
                Y = 0,
                Type = PomType.WATER,
            }
        );
        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId2,
                OwnerId = player.Client.PlayerId,
                X = 1,
                Y = 0,
                Type = PomType.WATER,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId1,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = true,
                },
                new()
                {
                    PomId = pomId2,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = true,
                },
            },
        };

        // Act
        await _phase.HandleMessageAsync(player, moveData);
        await _phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(10 - cost, player.Berries);
    }

    [Fact]
    public async Task HandleMessageAsync_OppositeWaterRouteMove_DeductsBerriesTwice()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        player.Berries = 10;
        int cost = _session.MatchConfig.Economy.Cost.WaterRoutes;
        var pomId1 = Guid.NewGuid();
        var pomId2 = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId1,
                OwnerId = player.Client.PlayerId,
                X = 1,
                Y = 0,
                Type = PomType.WATER,
            }
        );
        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId2,
                OwnerId = player.Client.PlayerId,
                X = 3,
                Y = 0,
                Type = PomType.WATER,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId1,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = true,
                },
                new()
                {
                    PomId = pomId2,
                    From = new Coordinate { X = 3, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                    WaterRoute = true,
                },
            },
        };

        // Act
        await _phase.HandleMessageAsync(player, moveData);
        await _phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(10 - (2 * cost), player.Berries);
    }

    [Fact]
    public async Task HandleMessageAsync_InsufficientBerries_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        player.Berries = 0;
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 1,
                Y = 0,
                Type = PomType.WATER,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = true,
                },
            },
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _phase.HandleMessageAsync(player, moveData)
        );
        Assert.Equal(ErrorCode.INSUFFICIENT_RESOURCES_MOVEMENT, ex.ErrorCode);
        Assert.Equal(0, player.Berries); // No deduction
    }

    [Fact]
    public async Task HandleMessageAsync_ValidWaterRouteMove_ReturnsTrue()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        player.Berries = 10;
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 1,
                Y = 0,
                Type = PomType.WATER,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                // (1,0) and (3,0) are connected via water route (1,0)->(2,0)->(3,0)
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = true,
                },
            },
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
        var player = await SetupRegisteredPlayerAsync();
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                // (0,0) and (3,0) are NOT neighbors
                new()
                {
                    PomId = Guid.NewGuid(),
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                },
            },
        };

        // Act & Assert
        await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _phase.HandleMessageAsync(player, moveData)
        );
    }

    [Fact]
    public async Task HandleMessageAsync_DuplicatePomInMessage_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 0,
                Y = 0,
                Type = PomType.FIRE,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
            },
        };

        // Act & Assert
        await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _phase.HandleMessageAsync(player, moveData)
        );
    }

    [Fact]
    public async Task HandleMessageAsync_ValidAdjacentMove_ExecutesAtPhaseEnd()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 0,
                Y = 0,
                Type = PomType.FIRE,
            }
        );

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
            },
        };

        // Act
        await _phase.HandleMessageAsync(player, moveData);
        Assert.Equal(0, _ingame.Board.GetTeamSize(1, 0, player.Client.PlayerId)); // Not moved yet

        await _phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(1, _ingame.Board.GetTeamSize(1, 0, player.Client.PlayerId));
        Assert.Equal(0, _ingame.Board.GetTeamSize(0, 0, player.Client.PlayerId));
    }

    [Fact]
    public async Task HandleMessageAsync_MovedPomDoesntExist_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = Guid.NewGuid(),
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
            },
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData));
        Assert.Equal(ErrorCode.MOVED_POM_DOESNT_EXIST, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_PomNotOwned_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync("P1");
        var otherPlayer = await SetupRegisteredPlayerAsync("P2");
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = otherPlayer.Client.PlayerId,
            X = 0,
            Y = 0,
            Type = PomType.FIRE
        });

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                },
            },
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData));
        Assert.Equal(ErrorCode.POM_NOT_OWNED_BY_PLAYER, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_PomNotOnFromTerritory_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = player.Client.PlayerId,
            X = 0,
            Y = 0,
            Type = PomType.FIRE
        });

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 1, Y = 0 }, // Pom is at (0,0)
                    To = new Coordinate { X = 0, Y = 0 },
                },
            },
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData));
        Assert.Equal(ErrorCode.POM_NOT_ON_TERRITORY_MOVE, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_MoveToInvalidTile_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = player.Client.PlayerId,
            X = 0,
            Y = 0,
            Type = PomType.FIRE
        });

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 99, Y = 99 }, // Invalid tile
                },
            },
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData));
        Assert.Equal(ErrorCode.POM_MOVE_INVALID_TILE, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_WaterRouteMismatch_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();

        _ingame.Board.AddPom(new Pom
        {
            PomId = pomId,
            OwnerId = player.Client.PlayerId,
            X = 0,
            Y = 0,
            Type = PomType.FIRE
        });

        // Case 1: Trying to use WaterRoute on a normal edge
        var moveData1 = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = 1, Y = 0 },
                    WaterRoute = true
                }
            }
        };
        var ex1 = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData1));
        Assert.Equal(ErrorCode.MOVE_NOT_A_WATERROUTE, ex1.ErrorCode);

        // Case 2: Trying to use normal move on a water route
        var firstPom = _ingame.Board.AllPoms.First();
        _ingame.Board.MovePom(firstPom, 0, 0, 1, 0); // Move to water start
        var moveData2 = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 1, Y = 0 },
                    To = new Coordinate { X = 3, Y = 0 },
                    WaterRoute = false
                }
            }
        };
        var ex2 = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData2));
        Assert.Equal(ErrorCode.MOVE_REQUIRE_WATERROUTE, ex2.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_CapacityExceeded_ThrowsProtocolViolationException()
    {
        // Arrange
        var player = await SetupRegisteredPlayerAsync();
        var pomId = Guid.NewGuid();
        var targetX = 1; var targetY = 0;

        _ingame.Board.AddPom(
            new Pom
            {
                PomId = pomId,
                OwnerId = player.Client.PlayerId,
                X = 0,
                Y = 0,
                Type = PomType.FIRE,
            }
        );

        // Fill target tile to capacity
        var tile = _session.BoardConfig.TileMap[(targetX, targetY)];
        int capacity = _session.MatchConfig.Match.MaxPoms.GetValueOrDefault(
            tile.Type,
            _session.MatchConfig.Match.MaxPoms[TileType.NORMAL]
        );
        for (int i = 0; i < capacity; i++)
        {
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player.Client.PlayerId,
                    X = targetX,
                    Y = targetY,
                    Type = PomType.FIRE,
                }
            );
        }

        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new()
                {
                    PomId = pomId,
                    From = new Coordinate { X = 0, Y = 0 },
                    To = new Coordinate { X = targetX, Y = targetY }
                }
            }
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, moveData));
        Assert.Equal(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_MOVEMENT, ex.ErrorCode);
    }
}
