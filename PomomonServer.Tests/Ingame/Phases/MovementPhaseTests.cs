using PomomonServer.Ingame;
using PomomonShared.Models;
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

    [Fact]
    public void TeamZ_RemainsInactive_BeforeStartRound()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 3;

        var session = new Session(Guid.NewGuid(), matchConfig, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);
        ingame.Board.TeamZPosition = MovementPhase.GetRandomWaterPosition(session, new Random());

        // Act & Assert
        ingame.CurrentRound = 1;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random());
        Assert.False(ingame.Board.IsTeamZActive);
        Assert.NotNull(ingame.Board.TeamZPosition); // Should still have an initial water field position

        ingame.CurrentRound = 2;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random());
        Assert.False(ingame.Board.IsTeamZActive);
    }

    [Fact]
    public void TeamZ_BecomesActive_AndPlacedOnWaterField_AtOrAfterStartRound()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 3;

        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 0, Y = 0, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA },
                new Tile { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 1 },
                    new Coordinate { X = 1, Y = 2 }
                }
            }
        };

        var session = new Session(Guid.NewGuid(), matchConfig, boardConfig, 10);
        var ingame = new IngameClass(session);

        // Act & Assert
        ingame.CurrentRound = 3;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random());

        Assert.True(ingame.Board.IsTeamZActive);
        Assert.NotNull(ingame.Board.TeamZPosition);

        // Assert that the placed position is indeed one of the water route coordinates
        var expectedCoords = boardConfig.WaterRoutes[0];
        Assert.Contains(expectedCoords, c => c.X == ingame.Board.TeamZPosition.X && c.Y == ingame.Board.TeamZPosition.Y);
    }

    [Fact]
    public void TeamZ_Movement_IdentifiesMaximumPoms()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 1;

        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 0, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                new Tile { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER },
                new Tile { X = 3, Y = 3, Type = TileType.NORMAL, Terrain = TerrainType.FOREST }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 1 }
                }
            }
        };

        var session = new Session(Guid.NewGuid(), matchConfig, boardConfig, 10);
        var ingame = new IngameClass(session);
        var phase = new MovementPhase(ingame, session);

        // Put Poms on board: (0,0) has 2 Poms, (2,2) has 5 Poms, (3,3) has 1 Pom
        var ownerId = Guid.NewGuid();
        AddPoms(ingame, ownerId, 0, 0, 2);
        AddPoms(ingame, ownerId, 2, 2, 5);
        AddPoms(ingame, ownerId, 3, 3, 1);

        ingame.CurrentRound = 1;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random()); // Team-Z becomes active

        // Act
        ExecuteTeamZMovement(phase);

        // Assert
        Assert.Single(ingame.Board.LastTeamZRoute);
        Assert.Equal(2, ingame.Board.LastTeamZRoute[0].X);
        Assert.Equal(2, ingame.Board.LastTeamZRoute[0].Y);

        // Escalates/escapes to water field (1, 1)
        Assert.NotNull(ingame.Board.TeamZPosition);
        Assert.Equal(1, ingame.Board.TeamZPosition.X);
        Assert.Equal(1, ingame.Board.TeamZPosition.Y);
    }

    [Fact]
    public void TeamZ_Movement_TiedMaximum_VisitsAll()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 1;

        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 0, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                new Tile { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER },
                new Tile { X = 3, Y = 3, Type = TileType.NORMAL, Terrain = TerrainType.FOREST }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 1 }
                }
            }
        };

        var session = new Session(Guid.NewGuid(), matchConfig, boardConfig, 10);
        var ingame = new IngameClass(session);
        var phase = new MovementPhase(ingame, session);

        // Put Poms on board: (0,0) has 5 Poms, (2,2) has 5 Poms, (3,3) has 1 Pom (Tie between (0,0) and (2,2))
        var ownerId = Guid.NewGuid();
        AddPoms(ingame, ownerId, 0, 0, 5);
        AddPoms(ingame, ownerId, 2, 2, 5);
        AddPoms(ingame, ownerId, 3, 3, 1);

        ingame.CurrentRound = 1;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random()); // Team-Z becomes active

        // Act
        ExecuteTeamZMovement(phase);

        // Assert
        Assert.Equal(2, ingame.Board.LastTeamZRoute.Count);
        Assert.Contains(ingame.Board.LastTeamZRoute, c => c.X == 0 && c.Y == 0);
        Assert.Contains(ingame.Board.LastTeamZRoute, c => c.X == 2 && c.Y == 2);

        // Escalates/escapes to water field (1, 1)
        Assert.NotNull(ingame.Board.TeamZPosition);
        Assert.Equal(1, ingame.Board.TeamZPosition.X);
        Assert.Equal(1, ingame.Board.TeamZPosition.Y);
    }

    [Fact]
    public void TeamZ_Theft_ControlledTerritory_OnlyStealsFromOwner()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 1;
        matchConfig.Match.TeamZStealPercentage = 0.42f;

        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 1 }
                }
            }
        };

        var session = new Session(Guid.NewGuid(), matchConfig, boardConfig, 10);
        var ingame = new IngameClass(session);
        var phase = new MovementPhase(ingame, session);

        var ownerId = Guid.NewGuid();
        var nonOwnerId = Guid.NewGuid();

        // Control the territory
        ingame.Board.GetOrCreateTerritory(2, 2).OwnerPlayerId = ownerId;

        // Owner: 5 FIRE, 1 WATER, 4 PLANT
        AddPomsByType(ingame, ownerId, 2, 2, PomType.FIRE, 5);
        AddPomsByType(ingame, ownerId, 2, 2, PomType.WATER, 1);
        AddPomsByType(ingame, ownerId, 2, 2, PomType.PLANT, 4);

        // Non-Owner: 3 FIRE, 2 WATER, 1 PLANT
        AddPomsByType(ingame, nonOwnerId, 2, 2, PomType.FIRE, 3);
        AddPomsByType(ingame, nonOwnerId, 2, 2, PomType.WATER, 2);
        AddPomsByType(ingame, nonOwnerId, 2, 2, PomType.PLANT, 1);

        ingame.CurrentRound = 1;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random()); // Team-Z becomes active

        // Act
        ExecuteTeamZMovement(phase);

        // Assert
        // Owner should lose:
        // FIRE: 5 * 0.42 = 2.1 -> Math.Floor = 2. Remaining = 3
        // WATER: 1 * 0.42 = 0.42 -> Math.Floor = 0. Remaining = 1
        // PLANT: 4 * 0.42 = 1.68 -> Math.Floor = 1. Remaining = 3
        Assert.Equal(3, ingame.Board.GetTeamByType(2, 2, ownerId, PomType.FIRE));
        Assert.Equal(1, ingame.Board.GetTeamByType(2, 2, ownerId, PomType.WATER));
        Assert.Equal(3, ingame.Board.GetTeamByType(2, 2, ownerId, PomType.PLANT));

        // Non-owner should lose 0 Poms (remains exactly: 3, 2, 1)
        Assert.Equal(3, ingame.Board.GetTeamByType(2, 2, nonOwnerId, PomType.FIRE));
        Assert.Equal(2, ingame.Board.GetTeamByType(2, 2, nonOwnerId, PomType.WATER));
        Assert.Equal(1, ingame.Board.GetTeamByType(2, 2, nonOwnerId, PomType.PLANT));
    }

    [Fact]
    public void TeamZ_Theft_NeutralTerritory_StealsFromAll()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 1;
        matchConfig.Match.TeamZStealPercentage = 0.42f;

        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 1 }
                }
            }
        };

        var session = new Session(Guid.NewGuid(), matchConfig, boardConfig, 10);
        var ingame = new IngameClass(session);
        var phase = new MovementPhase(ingame, session);

        var playerA = Guid.NewGuid();
        var playerB = Guid.NewGuid();

        // Neutral territory (OwnerPlayerId is null by default)

        // Player A: 5 FIRE, 1 WATER, 4 PLANT
        AddPomsByType(ingame, playerA, 2, 2, PomType.FIRE, 5);
        AddPomsByType(ingame, playerA, 2, 2, PomType.WATER, 1);
        AddPomsByType(ingame, playerA, 2, 2, PomType.PLANT, 4);

        // Player B: 10 FIRE, 10 WATER, 10 PLANT
        AddPomsByType(ingame, playerB, 2, 2, PomType.FIRE, 10);
        AddPomsByType(ingame, playerB, 2, 2, PomType.WATER, 10);
        AddPomsByType(ingame, playerB, 2, 2, PomType.PLANT, 10);

        ingame.CurrentRound = 1;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random()); // Team-Z becomes active

        // Act
        ExecuteTeamZMovement(phase);

        // Assert
        // Player A should lose:
        // FIRE: 5 * 0.42 = 2.1 -> Math.Floor = 2. Remaining = 3
        // WATER: 1 * 0.42 = 0.42 -> Math.Floor = 0. Remaining = 1
        // PLANT: 4 * 0.42 = 1.68 -> Math.Floor = 1. Remaining = 3
        Assert.Equal(3, ingame.Board.GetTeamByType(2, 2, playerA, PomType.FIRE));
        Assert.Equal(1, ingame.Board.GetTeamByType(2, 2, playerA, PomType.WATER));
        Assert.Equal(3, ingame.Board.GetTeamByType(2, 2, playerA, PomType.PLANT));

        // Player B should lose:
        // FIRE: 10 * 0.42 = 4.2 -> Math.Floor = 4. Remaining = 6
        // WATER: 10 * 0.42 = 4.2 -> Math.Floor = 4. Remaining = 6
        // PLANT: 10 * 0.42 = 4.2 -> Math.Floor = 4. Remaining = 6
        Assert.Equal(6, ingame.Board.GetTeamByType(2, 2, playerB, PomType.FIRE));
        Assert.Equal(6, ingame.Board.GetTeamByType(2, 2, playerB, PomType.WATER));
        Assert.Equal(6, ingame.Board.GetTeamByType(2, 2, playerB, PomType.PLANT));
    }

    [Fact]
    public void TeamZ_Theft_PrecisionTest_ShouldNotLosePomsDueToFloatPrecision()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.TeamZStartRound = 1;
        matchConfig.Match.TeamZStealPercentage = 0.42f;

        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.GLACIER }
            },
            WaterRoutes = new List<List<Coordinate>>
            {
                new List<Coordinate>
                {
                    new Coordinate { X = 1, Y = 1 }
                }
            }
        };

        var session = new Session(Guid.NewGuid(), matchConfig, boardConfig, 10);
        var ingame = new IngameClass(session);
        var phase = new MovementPhase(ingame, session);

        var ownerId = Guid.NewGuid();

        // Control the territory
        ingame.Board.GetOrCreateTerritory(2, 2).OwnerPlayerId = ownerId;

        // Owner: exactly 100 FIRE poms
        AddPomsByType(ingame, ownerId, 2, 2, PomType.FIRE, 100);

        ingame.CurrentRound = 1;
        MovementPhase.CheckTeamZActivation(ingame, session, new Random()); // Team-Z becomes active

        // Act
        ExecuteTeamZMovement(phase);

        // Assert
        // With decimal precision: 100 * 0.42 = exactly 42. Remaining = 58
        // Without decimal precision (float): 100 * 0.42f = 41.999998 -> Math.Floor = 41. Remaining = 59 (precision loss!)
        Assert.Equal(58, ingame.Board.GetTeamByType(2, 2, ownerId, PomType.FIRE));
    }

    [Fact]
    public void GetRandomWaterPosition_NoWaterRoutesConfigured_FallsBackToRandomLandTile()
    {
        // Arrange
        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new Tile { X = 5, Y = 5, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA }
            },
            WaterRoutes = new List<List<Coordinate>>()
        };

        var session = new Session(Guid.NewGuid(), MatchConfig.Default, boardConfig, 10);

        // Act
        var result = MovementPhase.GetRandomWaterPosition(session, new Random());

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.X);
        Assert.Equal(5, result.Y);
    }

    private static void ExecuteTeamZMovement(MovementPhase phase)
    {
        var method = typeof(MovementPhase).GetMethod("ExecuteTeamZMovement", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method!.Invoke(phase, null);
    }

    private static void AddPoms(IngameClass ingame, Guid ownerId, int x, int y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerId,
                    Type = PomType.FIRE,
                    X = x,
                    Y = y,
                }
            );
        }
    }

    private static void AddPomsByType(IngameClass ingame, Guid ownerId, int x, int y, PomType type, int count)
    {
        for (int i = 0; i < count; i++)
        {
            ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerId,
                    Type = type,
                    X = x,
                    Y = y,
                }
            );
        }
    }
}
