using System.Reflection;
using PomomonServer.Ingame;
using PomomonServer.Ingame.Phases;
using PomomonShared.Models;
using PomomonServer.Network;
using Xunit;

namespace PomomonServer.Tests.Ingame;

public class TieBreakerTests
{
    private static (Guid WinnerId, WinReason Reason)? CallCheckVictory(EndPhase phase, int round)
    {
        var method = typeof(EndPhase).GetMethod(
            "CheckVictory",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        return ((Guid WinnerId, WinReason Reason)?)method!.Invoke(phase, [round]);
    }

    [Fact]
    public void DetermineTieBreakerWinner_MostArenas_Wins()
    {
        // Arrange
        var boardConfig = BoardConfig.Default;
        boardConfig.Tiles = new List<Tile>
        {
            new() { X = 0, Y = 0, Type = TileType.ARENA, Terrain = TerrainType.SAVANNA },
            new() { X = 1, Y = 1, Type = TileType.ARENA, Terrain = TerrainType.SAVANNA },
            new() { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
        };
        boardConfig.TileMap = boardConfig.Tiles.ToDictionary(t => (t.X, t.Y));

        var session = new Session(Guid.NewGuid(), MatchConfig.Default, boardConfig, 10);
        var ingame = new TestableIngameClass(session);
        var endPhase = new EndPhase(ingame, session);

        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER)
        );
        var p2 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER)
        );

        var playersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        )!;
        var players = (
            System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>
        )playersField.GetValue(ingame)!;
        players.TryAdd(p1Id, p1);
        players.TryAdd(p2Id, p2);

        // P1 has 1 arena, P2 has 0
        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;
        // Give P2 a normal territory so they are not eliminated
        ingame.Board.GetOrCreateTerritory(2, 2).OwnerPlayerId = p2Id;

        // Act
        var result = CallCheckVictory(endPhase, session.MatchConfig.Match.MaxRounds);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(p1Id, result.Value.WinnerId);
        Assert.Equal(WinReason.MOST_ARENAS_CONTROLLED, result.Value.Reason);
    }

    [Fact]
    public void DetermineTieBreakerWinner_MostTerritories_Wins_WhenArenasTied()
    {
        // Arrange
        var boardConfig = BoardConfig.Default;
        boardConfig.Tiles = new List<Tile>
        {
            new() { X = 0, Y = 0, Type = TileType.ARENA, Terrain = TerrainType.SAVANNA },
            new() { X = 1, Y = 1, Type = TileType.ARENA, Terrain = TerrainType.SAVANNA },
            new() { X = 2, Y = 2, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
            new() { X = 3, Y = 3, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
        };
        boardConfig.TileMap = boardConfig.Tiles.ToDictionary(t => (t.X, t.Y));

        var session = new Session(Guid.NewGuid(), MatchConfig.Default, boardConfig, 10);
        var ingame = new TestableIngameClass(session);
        var endPhase = new EndPhase(ingame, session);

        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER)
        );
        var p2 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER)
        );

        var playersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        )!;
        var players = (
            System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>
        )playersField.GetValue(ingame)!;
        players.TryAdd(p1Id, p1);
        players.TryAdd(p2Id, p2);

        // Both have 1 arena
        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;
        ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = p2Id;

        // P1 has 1 extra normal territory
        ingame.Board.GetOrCreateTerritory(2, 2).OwnerPlayerId = p1Id;

        // Act
        var result = CallCheckVictory(endPhase, session.MatchConfig.Match.MaxRounds);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(p1Id, result.Value.WinnerId);
        Assert.Equal(WinReason.MOST_TERRITORY_CONTROLLED, result.Value.Reason);
    }

    [Fact]
    public void DetermineTieBreakerWinner_MostPoms_Wins_WhenTerritoriesTied()
    {
        // Arrange
        var boardConfig = BoardConfig.Default;
        boardConfig.Tiles = new List<Tile>
        {
            new() { X = 0, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
            new() { X = 1, Y = 1, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
        };
        boardConfig.TileMap = boardConfig.Tiles.ToDictionary(t => (t.X, t.Y));

        var session = new Session(Guid.NewGuid(), MatchConfig.Default, boardConfig, 10);
        var ingame = new TestableIngameClass(session);
        var endPhase = new EndPhase(ingame, session);

        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER)
        );
        var p2 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER)
        );

        var playersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        )!;
        var players = (
            System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>
        )playersField.GetValue(ingame)!;
        players.TryAdd(p1Id, p1);
        players.TryAdd(p2Id, p2);

        // Both have 1 territory
        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;
        ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = p2Id;

        // P1 has more Poms
        ingame.Board.AddPom(
            new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = p1Id,
                Type = PomType.FIRE,
                X = 0,
                Y = 0,
            }
        );
        ingame.Board.AddPom(
            new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = p1Id,
                Type = PomType.FIRE,
                X = 0,
                Y = 0,
            }
        );
        ingame.Board.AddPom(
            new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = p2Id,
                Type = PomType.FIRE,
                X = 1,
                Y = 1,
            }
        );

        // Act
        var result = CallCheckVictory(endPhase, session.MatchConfig.Match.MaxRounds);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(p1Id, result.Value.WinnerId);
        Assert.Equal(WinReason.MOST_POMS_OWNED, result.Value.Reason);
    }

    [Fact]
    public void DetermineTieBreakerWinner_MostBerries_Wins_WhenPomsTied()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);
        var endPhase = new EndPhase(ingame, session);

        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER)
        )
        {
            Berries = 100,
        };
        var p2 = new IngamePlayer(
            Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER)
        )
        {
            Berries = 50,
        };

        var playersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        )!;
        var players = (
            System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>
        )playersField.GetValue(ingame)!;
        players.TryAdd(p1Id, p1);
        players.TryAdd(p2Id, p2);

        // Give both players a territory so they are not eliminated
        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;
        ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = p2Id;

        // Act
        var result = CallCheckVictory(endPhase, session.MatchConfig.Match.MaxRounds);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(p1Id, result.Value.WinnerId);
        Assert.Equal(WinReason.MOST_BERRIES_OWNED, result.Value.Reason);
    }

    private class TestableIngameClass : IngameClass
    {
        public TestableIngameClass(Session session)
            : base(session) { }

        protected override IngamePhase CreatePhaseInstance(PhaseType type) => null!;
    }
}
