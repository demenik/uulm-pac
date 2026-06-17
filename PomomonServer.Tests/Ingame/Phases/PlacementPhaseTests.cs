using PomomonServer.Ingame;
using PomomonServer.Ingame.States;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

public class PlacementPhaseTests
{
    private readonly Session _session;
    private readonly IngameClass _ingame;
    private readonly PhaseTester<PlacementPhase> _phaseTester;
    private PlacementPhase _phase => _phaseTester.Phase;

    public PlacementPhaseTests()
    {
        var board = new BoardConfig
        {
            Tiles = new List<Tile>
            {
                new() { X = 0, Y = 0, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA },
                new() { X = 1, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.FOREST },
            },
            WaterRoutes = new List<List<Coordinate>>()
        };

        foreach (var tile in board.Tiles)
        {
            board.TileMap[(tile.X, tile.Y)] = tile;
        }

        _session = new Session(Guid.NewGuid(), MatchConfig.Default, board, 10);
        _ingame = new IngameClass(_session);

        var ingameField = typeof(Session).GetField("_ingame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ingameField!.SetValue(_session, _ingame);

        _phaseTester = new PhaseTester<PlacementPhase>(new PlacementPhase(_ingame, _session));
    }

    [Fact]
    public async Task HandleMessageAsync_SufficientBerries_Success()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 100;
        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = client.PlayerId };

        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 1 } }
            }
        };

        // Act
        var result = await _phase.HandleMessageAsync(player, placementData);

        // Assert
        Assert.True(result);

        // Verify that it's queued by executing it
        await _phase.OnTimerExpiredAsync();
        Assert.Equal(96, player.Berries); // 100 - 4 (cost of 1 fire pom)
    }

    [Fact]
    public async Task HandleMessageAsync_InsufficientBerries_ThrowsException()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 0;
        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = client.PlayerId };

        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 1 } }
            }
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, placementData));
        Assert.Equal(ErrorCode.INSUFFICIENT_RESOURCES_PLACEMENT, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_ExceedCapacity_ThrowsException()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 100;
        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = client.PlayerId };

        // MatchConfig.Default.Match.MaxPoms[TileType.NORMAL] is 10 (since STARTFIELD is not explicitly defined)
        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 11 } }
            }
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, placementData));
        Assert.Equal(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_PLACEMENT, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_GroupedPlacementsExceedCapacity_ThrowsException()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 100;
        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = client.PlayerId };

        // Send two entries for the same tile that combined exceed the limit of 10
        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 6 } },
                new() { X = 0, Y = 0, Amount = new PomAmount { Water = 5 } }
            }
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, placementData));
        Assert.Equal(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_PLACEMENT, ex.ErrorCode);
    }

    [Fact]
    public async Task HandleMessageAsync_ArenaBonusCapacity_Success()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 1000;

        // Add an Arena tile
        var arenaTile = new Tile { X = 2, Y = 2, Type = TileType.ARENA, Terrain = TerrainType.VOLCANICSOIL };
        _session.BoardConfig.Tiles.Add(arenaTile);
        _session.BoardConfig.TileMap[(2, 2)] = arenaTile;
        _ingame.Board.Territories[(2, 2)] = new TerritoryState { OwnerPlayerId = client.PlayerId };

        // Arena limit is 20 in MatchConfig.Default
        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 2, Y = 2, Amount = new PomAmount { Fire = 20 } }
            }
        };

        // Act
        var result = await _phase.HandleMessageAsync(player, placementData);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task HandleMessageAsync_NotOwnedTerritory_ThrowsException()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 100;
        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = Guid.NewGuid() }; // Owned by someone else

        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 1 } }
            }
        };

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => _phase.HandleMessageAsync(player, placementData));
        Assert.Equal(ErrorCode.PLACEMENT_NOT_ALLOWED_TERRITORY, ex.ErrorCode);
    }

    [Fact]
    public async Task OnTimerExpiredAsync_ExecutesPlacementAndDeduction()
    {
        // Arrange
        var client = Helpers.CreateTestConnectedClient(sessionId: _session.Id);
        await _session.AddPlayerAsync(client);
        await _session.StartGame();

        var player = _ingame.GetPlayer(client.PlayerId)!;
        player.Berries = 10;
        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = client.PlayerId };

        var initialPomCount = _ingame.Board.GetTeamSize(0, 0, player.Client.PlayerId);

        var placementData = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 1 } } // Cost for Fire is 4
            }
        };

        await _phase.HandleMessageAsync(player, placementData);

        // Act
        await _phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(6, player.Berries); // 10 - 4 = 6
        Assert.Equal(initialPomCount + 1, _ingame.Board.GetTeamSize(0, 0, player.Client.PlayerId));

        var placedPom = _ingame.Board.AllPoms.First(p => p.OwnerId == player.Client.PlayerId && p.X == 0 && p.Y == 0);
        Assert.Equal(PomType.FIRE, placedPom.Type);
    }

    [Fact]
    public async Task OnTimerExpiredAsync_SendsPlaceUpdateMessageToAllParticipants()
    {
        // Arrange
        // Make the second tile a STARTFIELD to support 2 players on this board
        var tileAt10 = _session.BoardConfig.Tiles.First(t => t.X == 1 && t.Y == 0);
        tileAt10.Type = TileType.STARTFIELD;

        var socket1 = new FakeWebSocket();
        var client1 = Helpers.CreateTestConnectedClient(socket: socket1, sessionId: _session.Id, name: "Player1");
        await _session.AddPlayerAsync(client1);

        var socket2 = new FakeWebSocket();
        var client2 = Helpers.CreateTestConnectedClient(socket: socket2, sessionId: _session.Id, name: "Player2");
        await _session.AddPlayerAsync(client2);

        await _session.StartGame();

        var player1 = _ingame.GetPlayer(client1.PlayerId)!;
        var player2 = _ingame.GetPlayer(client2.PlayerId)!;
        
        player1.Berries = 10;
        player2.Berries = 20;

        _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = client1.PlayerId };
        _ingame.Board.Territories[(1, 0)] = new TerritoryState { OwnerPlayerId = client2.PlayerId };

        var placementData1 = new PomPlacementData
        {
            Placements = new List<PlacementEntry>
            {
                new() { X = 0, Y = 0, Amount = new PomAmount { Fire = 1 } } // Cost for Fire is 4
            }
        };

        // Player 1 places, Player 2 does not place anything
        await _phase.HandleMessageAsync(player1, placementData1);

        socket1.ClearSentMessages();
        socket2.ClearSentMessages();

        // Act
        await _phase.OnTimerExpiredAsync();

        // Assert
        // Verify Player 1's socket received the PLACE_UPDATE message
        var placeUpdateMsg = socket1.SentMessages
            .Select(m => m.UncheckedParseMessage())
            .FirstOrDefault(m => m.Type == MessageType.PLACE_UPDATE);

        Assert.NotNull(placeUpdateMsg.Payload);
        var placeUpdateData = Assert.IsType<PlaceUpdateData>(placeUpdateMsg.Payload);

        // Verify newly placed Poms
        Assert.Single(placeUpdateData.Poms);
        var placedPom = placeUpdateData.Poms.First();
        Assert.Equal(PomType.FIRE, placedPom.Type);
        Assert.Equal(client1.PlayerId, placedPom.OwnerId);
        Assert.Equal(0, placedPom.X);
        Assert.Equal(0, placedPom.Y);
        Assert.True(placedPom.IsNewThisRound);

        // Verify berries amounts for both players
        Assert.Equal(2, placeUpdateData.BerriesAmount.Count);

        var p1Info = placeUpdateData.BerriesAmount.First(b => b.PlayerId == client1.PlayerId);
        Assert.Equal(4, p1Info.Spent);
        Assert.Equal(0, p1Info.Gained);
        Assert.Equal(6, p1Info.Total); // 10 - 4 = 6

        var p2Info = placeUpdateData.BerriesAmount.First(b => b.PlayerId == client2.PlayerId);
        Assert.Equal(0, p2Info.Spent);
        Assert.Equal(0, p2Info.Gained);
        Assert.Equal(20, p2Info.Total);
    }
}
