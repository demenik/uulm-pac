using System.Collections.Concurrent;
using PomomonServer.Ingame;
using PomomonServer.Ingame.Phases;
using PomomonShared.Models;
using PomomonServer.Network;
using PomomonServer.Ingame.States;

namespace PomomonServer.Tests.Ingame.Phases;

public class EndPhaseTests
{
    private readonly Session _session;
    private readonly IngameClass _ingame;
    private readonly EndPhase _phase;
    private readonly Guid _sessionId = Guid.NewGuid();

    private readonly IngamePlayer _player1;
    private readonly IngamePlayer _player2;

    public EndPhaseTests()
    {
        var matchConfig = MatchConfig.Default;
        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>(),
            WaterRoutes = new List<List<Coordinate>>(),
        };

        _session = new Session(_sessionId, matchConfig, boardConfig, 5);
        _ingame = new IngameClass(_session);
        _phase = new EndPhase(_ingame, _session);

        _player1 = CreateTestPlayer(Guid.NewGuid(), "Player1", 10);
        _player2 = CreateTestPlayer(Guid.NewGuid(), "Player2", 5);
    }

    private IngamePlayer CreateTestPlayer(Guid playerId, string name, int berries)
    {
        var client = Helpers.CreateTestConnectedClient(playerId, _sessionId, name);
        // Ensure player is in the session for broadcasting
        var playersField = typeof(Session).GetField(
            "_players",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var players =
            (ConcurrentDictionary<Guid, ConnectedClient>)playersField!.GetValue(_session)!;
        players.TryAdd(client.PlayerId, client);

        return new IngamePlayer(client) { Berries = berries };
    }

    private Pom CreateTestPom(PomType type, Guid pomID, Guid ownderId, int x, int y, bool fed) =>
        new()
        {
            Fed = fed,
            Type = type,
            X = x,
            Y = y,
            OwnerId = ownderId,
            PomId = pomID,
        };

    [Fact]
    public async Task StartAsync_PomFlees_WhenFleeChanceIs100Percent()
    {
        // Arrange
        _session.MatchConfig.Match.PomFleeChance = 1.0f;

        var pom1 = CreateTestPom(
            PomType.FIRE,
            Guid.NewGuid(),
            _player1.Client.PlayerId,
            0,
            0,
            false
        );
        var pom2 = CreateTestPom(
            PomType.WATER,
            Guid.NewGuid(),
            _player1.Client.PlayerId,
            0,
            0,
            true
        );

        _ingame.Board.AddPom(pom1);
        _ingame.Board.AddPom(pom2);
        pom1.IsNewThisRound = false;
        pom2.IsNewThisRound = false;
        pom1.Fed = false;
        pom2.Fed = true;

        // Act
        await _phase.StartAsync(1);

        // Assert
        Assert.Single(_ingame.Board.AllPoms);
        Assert.DoesNotContain(pom1, _ingame.Board.AllPoms);
    }

    [Fact]
    public async Task StartAsync_PomSurvives_WhenFleeChanceIs0Percent()
    {
        // Arrange
        _session.MatchConfig.Match.PomFleeChance = 0f;

        var pom1 = CreateTestPom(
            PomType.FIRE,
            Guid.NewGuid(),
            _player1.Client.PlayerId,
            0,
            0,
            false
        );
        var pom2 = CreateTestPom(
            PomType.WATER,
            Guid.NewGuid(),
            _player1.Client.PlayerId,
            0,
            0,
            true
        );

        _ingame.Board.AddPom(pom1);
        _ingame.Board.AddPom(pom2);
        pom1.IsNewThisRound = false;
        pom2.IsNewThisRound = false;
        pom1.Fed = false;
        pom2.Fed = true;

        // Act
        await _phase.StartAsync(1);

        // Assert
        Assert.Equal(2, _ingame.Board.AllPoms.Count());
        Assert.Contains(pom1, _ingame.Board.AllPoms);
        Assert.Contains(pom2, _ingame.Board.AllPoms);
    }

    [Fact]
    public async Task StartAsync_NewPomDoesNotFlee_EvenIfUnfed()
    {
        // Arrange
        _session.MatchConfig.Match.PomFleeChance = 1.0f;

        var pom1 = CreateTestPom(
            PomType.FIRE,
            Guid.NewGuid(),
            _player1.Client.PlayerId,
            0,
            0,
            false
        );
        _ingame.Board.AddPom(pom1);
        pom1.Fed = false;

        // Act
        await _phase.StartAsync(1);

        // Assert
        Assert.Contains(pom1, _ingame.Board.AllPoms);
        Assert.False(pom1.IsNewThisRound);
    }

    [Fact]
    public async Task StartAsync_EliminatesPlayer_WhenNoPomsAndNoTerritories()
    {
        // Arrange
        var player1Id = _player1.Client.PlayerId;
        var player2Id = _player2.Client.PlayerId;

        // Register players in IngameClass via reflection since _ingamePlayers is private
        var field = typeof(IngameClass).GetField("_ingamePlayers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var ingamePlayers = (System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>)field!.GetValue(_ingame)!;
        ingamePlayers.TryAdd(player1Id, _player1);
        ingamePlayers.TryAdd(player2Id, _player2);

        // Player 1 has a Pom and a Territory
        _ingame.Board.AddPom(CreateTestPom(PomType.FIRE, Guid.NewGuid(), player1Id, 0, 0, true));
        _ingame.Board.Territories.TryAdd((0, 0), new TerritoryState { OwnerPlayerId = player1Id });

        // Player 2 has nothing (0 Poms, 0 Territories)

        // Act
        await _phase.StartAsync(1);

        // Assert
        Assert.False(_player1.IsEliminated);
        Assert.True(_player2.IsEliminated);
    }

    [Fact]
    public async Task StartAsync_ArenaVictory_TriggersHandleVictory()
    {
        // Arrange
        var p1Id = _player1.Client.PlayerId;
        var p2Id = _player2.Client.PlayerId;
        var arena1 = new Tile
        {
            X = 0,
            Y = 0,
            Type = TileType.ARENA,
            Terrain = TerrainType.SAVANNA,
        };
        var arena2 = new Tile
        {
            X = 1,
            Y = 1,
            Type = TileType.ARENA,
            Terrain = TerrainType.SAVANNA,
        };
        var normalTile = new Tile
        {
            X = 2,
            Y = 2,
            Type = TileType.NORMAL,
            Terrain = TerrainType.SAVANNA,
        };

        _session.BoardConfig.Tiles.Add(arena1);
        _session.BoardConfig.Tiles.Add(arena2);
        _session.BoardConfig.Tiles.Add(normalTile);

        _session.BoardConfig.TileMap[(arena1.X, arena1.Y)] = arena1;
        _session.BoardConfig.TileMap[(arena2.X, arena2.Y)] = arena2;
        _session.BoardConfig.TileMap[(normalTile.X, normalTile.Y)] = normalTile;

        // Add players to ingame
        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var ingamePlayers =
            (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(_ingame)!;
        ingamePlayers.TryAdd(p1Id, _player1);
        ingamePlayers.TryAdd(p2Id, _player2);

        // Give p1 all arenas
        _ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;
        _ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = p1Id;
        // Give p2 a normal territory so it's not ONLY_PLAYER_WITH_POMS
        _ingame.Board.GetOrCreateTerritory(2, 2).OwnerPlayerId = p2Id;

        // Act
        await _phase.StartAsync(1);

        // Assert
        var socketField = typeof(ConnectedClient).GetField(
            "_socket",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var socket = (FakeWebSocket)socketField!.GetValue(_player1.Client)!;
        Assert.Contains(
            socket.SentMessages,
            m =>
                m.Contains("VICTORY")
                && m.Contains(p1Id.ToString())
                && m.Contains("ALL_ARENAS_CONTROLLED")
        );
    }

    [Fact]
    public async Task StartAsync_EliminatesPlayers_AndTriggersLastPlayerVictory()
    {
        // Arrange
        var p1Id = _player1.Client.PlayerId;
        var p2Id = _player2.Client.PlayerId;

        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var ingamePlayers =
            (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(_ingame)!;
        ingamePlayers.TryAdd(p1Id, _player1);
        ingamePlayers.TryAdd(p2Id, _player2);

        // P1 has a territory
        _ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;
        // P2 has nothing

        // Act
        await _phase.StartAsync(1);

        // Assert
        Assert.True(_player2.IsEliminated);
        var socketField = typeof(ConnectedClient).GetField(
            "_socket",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var socket = (FakeWebSocket)socketField!.GetValue(_player1.Client)!;
        Assert.Contains(
            socket.SentMessages,
            m =>
                m.Contains("VICTORY")
                && m.Contains(p1Id.ToString())
                && m.Contains("ONLY_PLAYER_WITH_POMS")
        );
    }

    [Fact]
    public void GetChangedTerritories_ReturnsChange_WhenStrongestTeamMeetsThresholdAndOwnerDiffers()
    {
        // Arrange
        var strongestOwner = Guid.NewGuid();
        var previousOwner = Guid.NewGuid();

        _ingame.Board.GetOrCreateTerritory(2, 0).OwnerPlayerId = previousOwner;
        AddPoms(_ingame, strongestOwner, 2, 0, 4);
        AddPoms(_ingame, previousOwner, 2, 0, 1);

        _session.BoardConfig.TileMap[(2, 0)] = new Tile { X = 2, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA };

        // Act
        var changed = _phase.GetChangedTerritories();

        // Assert
        var entry = Assert.Single(changed);
        Assert.Equal(2, entry.X);
        Assert.Equal(0, entry.Y);
        Assert.Equal(strongestOwner, entry.OwnerId);
    }

    [Fact]
    public void GetChangedTerritories_ReturnsNoChange_WhenTieForFirst()
    {
        // Arrange
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();

        _ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = Guid.NewGuid();
        AddPoms(_ingame, ownerA, 1, 1, 2);
        AddPoms(_ingame, ownerB, 1, 1, 2);

        _session.BoardConfig.TileMap[(1, 1)] = new Tile { X = 1, Y = 1, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA };

        // Act
        var changed = _phase.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void GetChangedTerritories_ReturnsNoChange_WhenStrongestTeamBelowThreshold()
    {
        // Arrange
        var strongestOwner = Guid.NewGuid();
        var previousOwner = Guid.NewGuid();

        _ingame.Board.GetOrCreateTerritory(0, 1).OwnerPlayerId = previousOwner;
        AddPoms(_ingame, strongestOwner, 0, 1, 2);
        AddPoms(_ingame, previousOwner, 0, 1, 1);

        _session.BoardConfig.TileMap[(0, 1)] = new Tile { X = 0, Y = 1, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA };

        // Act
        var changed = _phase.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void GetChangedTerritories_ReturnsNoChange_WhenOwnerAlreadyStrongest()
    {
        // Arrange
        var currentOwner = Guid.NewGuid();
        var otherOwner = Guid.NewGuid();

        _ingame.Board.GetOrCreateTerritory(1, 0).OwnerPlayerId = currentOwner;
        AddPoms(_ingame, currentOwner, 1, 0, 3);
        AddPoms(_ingame, otherOwner, 1, 0, 1);

        _session.BoardConfig.TileMap[(1, 0)] = new Tile { X = 1, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA };

        // Act
        var changed = _phase.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void GetChangedTerritories_SkipsTerritory_WhenTileMapHasNoEntry()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.PomsToCaptureTile[TileType.NORMAL] = 1;

        var strongestOwner = Guid.NewGuid();
        var previousOwner = Guid.NewGuid();

        _ingame.Board.GetOrCreateTerritory(99, 99).OwnerPlayerId = previousOwner;
        AddPoms(_ingame, strongestOwner, 99, 99, 2);

        // Act
        var changed = _phase.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void ApplyTerritoryOwnershipChanges_UpdatesOwners_AndCreatesMissingTerritory_AndSavesSnapshot()
    {
        // Arrange
        var existingOwner = Guid.NewGuid();
        var updatedOwner = Guid.NewGuid();
        var newTerritoryOwner = Guid.NewGuid();

        _ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = existingOwner;

        _ingame.CurrentPhase = _phase;
        var historyBefore = _phase.RoundHistory.Count;

        var changes = new List<Territory>
        {
            new()
            {
                X = 0,
                Y = 0,
                OwnerId = updatedOwner,
            },
            new()
            {
                X = 2,
                Y = 0,
                OwnerId = newTerritoryOwner,
            },
        };

        // Act
        _phase.ApplyTerritoryOwnershipChanges(changes);
        _phase.SaveRoundSnapshot();

        // Assert
        Assert.Equal(updatedOwner, _ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId);
        Assert.Equal(newTerritoryOwner, _ingame.Board.GetOrCreateTerritory(2, 0).OwnerPlayerId);
        Assert.Equal(historyBefore + 1, _phase.RoundHistory.Count);
    }

    [Fact]
    public void ApplyTerritoryOwnershipChanges_WithEmptyList_StillSavesSnapshot()
    {
        // Arrange
        _ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = Guid.NewGuid();

        _ingame.CurrentPhase = _phase;
        var historyBefore = _phase.RoundHistory.Count;

        // Act
        _phase.ApplyTerritoryOwnershipChanges([]);
        _phase.SaveRoundSnapshot();

        // Assert
        Assert.Equal(historyBefore + 1, _phase.RoundHistory.Count);
    }

    [Fact]
    public void RoundHistory_PersistsAcrossEndPhaseInstances()
    {
        // Arrange
        _ingame.CurrentRound = 1;
        var firstEndPhase = new EndPhase(_ingame, _session);
        var secondEndPhase = new EndPhase(_ingame, _session);

        // Act
        firstEndPhase.SaveRoundSnapshot();
        _ingame.CurrentRound = 2;
        secondEndPhase.SaveRoundSnapshot();

        // Assert
        Assert.True(secondEndPhase.RoundHistory.ContainsKey(1));
        Assert.True(secondEndPhase.RoundHistory.ContainsKey(2));
        Assert.Equal(2, secondEndPhase.RoundHistory.Count);
    }

    [Fact]
    public async Task StartAsync_SendsPhaseStartBeforeEndMessage()
    {
        // Arrange
        var p1Id = _player1.Client.PlayerId;
        var p2Id = _player2.Client.PlayerId;

        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var ingamePlayers =
            (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(_ingame)!;
        ingamePlayers.TryAdd(p1Id, _player1);
        ingamePlayers.TryAdd(p2Id, _player2);

        // Act
        await _phase.StartAsync(1);

        // Assert
        var socketField = typeof(ConnectedClient).GetField(
            "_socket",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var socket = (FakeWebSocket)socketField!.GetValue(_player1.Client)!;

        var messages = socket.SentMessages.ToList();
        var phaseStartIndex = messages.FindIndex(m => m.Contains("PHASE_START"));
        var endMessageIndex = messages.FindIndex(m => m.Contains("END_MESSAGE"));

        Assert.NotEqual(-1, phaseStartIndex);
        Assert.NotEqual(-1, endMessageIndex);
        Assert.True(phaseStartIndex < endMessageIndex, "PHASE_START should be sent before END_MESSAGE");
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
                    X = x,
                    Y = y,
                    Type = PomType.WATER,
                }
            );
        }
    }
}
