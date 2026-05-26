using System.Collections.Concurrent;
using System.Reflection;
using PomomonServer.Ingame;
using PomomonServer.Ingame.Phases;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

public class IngameStatisticsTests
{
    private readonly MatchConfig _config = MatchConfig.Default;
    private readonly BoardConfig _boardConfig = BoardConfig.Default;

    [Fact]
    public async Task HandleGameStarted_TracksInitialPoms()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), _config, _boardConfig, 10);
        var ingame = new IngameClass(session);

        var ingameField = typeof(Session).GetField("_ingame", BindingFlags.NonPublic | BindingFlags.Instance);
        ingameField!.SetValue(session, ingame);

        var p1Id = Guid.NewGuid();
        await session.AddPlayerAsync(Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER));

        // Act
        await session.StartGame();

        // Assert
        var player = ingame.GetPlayer(p1Id);
        Assert.NotNull(player);

        Assert.Equal(0, player.Stats.BoughtPoms);

        // Initial 10 + 2 from first SupplyPhase (1 territory owned)
        var expectedBerries = _config.Economy.Start.Berries + _config.Economy.Income.Tile;
        Assert.Equal(expectedBerries, player.Stats.GainedBerries);
    }

    [Fact]
    public void ApplyTerritoryOwnershipChanges_TracksGainedAndLostTiles()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), _config, _boardConfig, 10);
        var ingame = new IngameClass(session);
        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1Client = Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER);
        var p2Client = Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER);

        var ingamePlayersField = typeof(IngameClass).GetField("_ingamePlayers", BindingFlags.NonPublic | BindingFlags.Instance);
        var ingamePlayers = (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;

        var p1 = new IngamePlayer(p1Client);
        var p2 = new IngamePlayer(p2Client);
        ingamePlayers.TryAdd(p1Id, p1);
        ingamePlayers.TryAdd(p2Id, p2);

        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;

        var changes = new List<Territory>
        {
            new() { X = 0, Y = 0, OwnerId = p2Id }, // P1 loses to P2
            new() { X = 1, Y = 0, OwnerId = p1Id }  // P1 gains new tile
        };

        var endPhase = new EndPhase(ingame, session);

        // Act
        endPhase.ApplyTerritoryOwnershipChanges(changes);

        // Assert
        Assert.Equal(1, p1.Stats.GainedTiles);
        Assert.Equal(1, p1.Stats.LostTiles);
        Assert.Equal(1, p2.Stats.GainedTiles);
        Assert.Equal(0, p2.Stats.LostTiles);
    }

    [Fact]
    public async Task FightingPhase_TracksCombatStats()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), _config, _boardConfig, 10);
        var ingame = new IngameClass(session);
        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1Client = Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER);
        var p2Client = Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER);

        var ingamePlayersField = typeof(IngameClass).GetField("_ingamePlayers", BindingFlags.NonPublic | BindingFlags.Instance);
        var ingamePlayers = (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;

        var p1 = new IngamePlayer(p1Client);
        var p2 = new IngamePlayer(p2Client);
        ingamePlayers.TryAdd(p1Id, p1);
        ingamePlayers.TryAdd(p2Id, p2);

        // Setup a fight on (0,0)
        var p1Pom = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.FIRE, X = 0, Y = 0 };
        var p2Pom = new Pom { PomId = Guid.NewGuid(), OwnerId = p2Id, Type = PomType.PLANT, X = 0, Y = 0 };
        ingame.Board.AddPom(p1Pom);
        ingame.Board.AddPom(p2Pom);

        var phase = new FightingPhase(ingame, session);
        var fightData = new PomFightData
        {
            Attacks = new List<FightRequestEntry>
            {
                new() { X = 0, Y = 0, Target = p2Id }
            }
        };

        await phase.HandleMessageAsync(p1, fightData);

        // Act
        await phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(1, p1.Stats.WonFights);
        Assert.Equal(0, p1.Stats.LostFights);
        Assert.Equal(0, p2.Stats.WonFights);
        Assert.Equal(1, p2.Stats.LostFights);

        // P2 should have lost their Pom (Fire has advantage against Plant)
        Assert.Equal(1, p2.Stats.LostPoms);
    }

    [Fact]
    public async Task EndPhase_TracksFledPomsAndMostUsedPoms()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), _config, _boardConfig, 10);
        var ingame = new IngameClass(session);
        var p1Id = Guid.NewGuid();
        var p1Client = Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER);

        var ingamePlayersField = typeof(IngameClass).GetField("_ingamePlayers", BindingFlags.NonPublic | BindingFlags.Instance);
        var ingamePlayers = (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;

        var p1 = new IngamePlayer(p1Client);
        ingamePlayers.TryAdd(p1Id, p1);

        // Add unfed Pom (not new this round)
        var pom = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.WATER, X = 0, Y = 0, Fed = false, IsNewThisRound = false };
        var pom2 = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.WATER, X = 0, Y = 0, Fed = false, IsNewThisRound = false };
        var po3 = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.FIRE, X = 0, Y = 0, Fed = false, IsNewThisRound = false };
        var po4 = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.PLANT, X = 0, Y = 0, Fed = false, IsNewThisRound = false };
        ingame.Board.AddPom(pom);

        _config.Match.PomFleeChance = 1.0f;

        var phase = new EndPhase(ingame, session);

        // Act
        await phase.StartAsync(1);

        // Assert
        Assert.Equal(1, p1.Stats.FledPoms);

        Assert.Equal(PomType.WATER, p1.Stats.MostUsedPomType); // WATER was used 2 times, FIRE and PLANT only once
    }

    [Fact]
    public async Task MovementPhase_TracksSwimStats()
    {
        // Arrange
        var boardConfig = BoardConfig.Default;
        var route = new List<Coordinate>
        {
            new() { X = 0, Y = 0 },
            new() { X = 1, Y = 1 },
            new() { X = 2, Y = 0 }
        };
        boardConfig.WaterRoutes.Add(route);
        boardConfig.GraphEdges[(0, 0)] = new List<(int, int)> { (1, 0), (0, 1), (2, 0) };
        boardConfig.GraphEdges[(2, 0)] = new List<(int, int)> { (1, 0), (2, 1), (0, 0) };

        var session = new Session(Guid.NewGuid(), _config, boardConfig, 10);
        var ingame = new IngameClass(session);
        var p1Id = Guid.NewGuid();
        var p1Client = Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER);

        var ingamePlayersField = typeof(IngameClass).GetField("_ingamePlayers", BindingFlags.NonPublic | BindingFlags.Instance);
        var ingamePlayers = (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;

        var p1 = new IngamePlayer(p1Client);
        p1.Berries = 100;
        ingamePlayers.TryAdd(p1Id, p1);

        var pom = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.WATER, X = 0, Y = 0 };
        ingame.Board.AddPom(pom);

        var phase = new MovementPhase(ingame, session);
        var moveData = new PomMovementData
        {
            Moves = new List<MoveEntry>
            {
                new() { PomId = pom.PomId, From = new Coordinate { X = 0, Y = 0 }, To = new Coordinate { X = 2, Y = 0 }, WaterRoute = true }
            }
        };

        await phase.HandleMessageAsync(p1, moveData);

        // Act
        await phase.OnTimerExpiredAsync();

        // Assert
        Assert.Equal(1, p1.Stats.SwimAmount);
        // Water route cost is 2 in default config
        Assert.Equal(2, p1.Stats.SoldBerries);
    }

    [Fact]
    public async Task ApplyTerritoryOwnership_SnapshotSafesRight()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), _config, _boardConfig, 10);
        var ingame = new IngameClass(session);
        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        var p1Client = Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1");
        var p2Client = Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2");

        var ingamePlayersField = typeof(IngameClass).GetField("_ingamePlayers", BindingFlags.NonPublic | BindingFlags.Instance);
        var ingamePlayers = (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;

        var p1 = new IngamePlayer(p1Client);
        var p2 = new IngamePlayer(p2Client);
        ingamePlayers.TryAdd(p1Id, p1);
        ingamePlayers.TryAdd(p2Id, p2);

        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = p1Id;

        var pom = new Pom { PomId = Guid.NewGuid(), OwnerId = p1Id, Type = PomType.WATER, X = 0, Y = 0 };
        ingame.Board.AddPom(pom);

        p1.WonFightsThisRound = 1; // Simulate that P1 won a fight this round

        var changes = new List<Territory>
        {
            new() { X = 0, Y = 0, OwnerId = p2Id }, // P1 loses to P2
            new() { X = 1, Y = 0, OwnerId = p1Id }  // P1 gains new tile
        };

        // Act
        var endPhase = new EndPhase(ingame, session);
        ingame.CurrentPhase = endPhase;

        endPhase.ApplyTerritoryOwnershipChanges(changes);
        endPhase.SaveRoundSnapshot();

        p1.WonFightsThisRound = 0;
        p1.AddBerries(50);

        // Assert
        Assert.True(endPhase.RoundHistory.ContainsKey(1));
        var snapshot = endPhase.RoundHistory[1][p1Id];

        Assert.Equal(1, snapshot.TerritoryCount); // P1 lost (0,0) but gained (1,0)
        Assert.Equal(1, snapshot.PomCount);
        Assert.Equal(1, snapshot.WonFights);
        Assert.Equal(p1.Berries - 50, snapshot.BerryCount); // Snapshot should have old berry count
    }
}
