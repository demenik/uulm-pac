using System.Text.Json;
using Moq;
using PomomonServer.Ingame;
using PomomonServer.Ingame.Phases;
using PomomonServer.Ingame.States;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame.Phases;

public class EndPhaseTests
{
    private readonly Mock<Session> _mockSession;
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

        _mockSession = new Mock<Session>(_sessionId, matchConfig, boardConfig, 5);
        _ingame = new IngameClass(_mockSession.Object);
        _phase = new EndPhase(_ingame, _mockSession.Object);


        _player1 = CreateTestPlayer(Guid.NewGuid(), "Player1", 10);
        _player2 = CreateTestPlayer(Guid.NewGuid(), "Player2", 5);
    }

    private IngamePlayer CreateTestPlayer(Guid playerId, string name, int berries)
    {
        var client = Helpers.CreateTestConnectedClient(playerId, _sessionId, name);
        return new IngamePlayer(client) { Berries = berries };
    }

    private Pom CreateTestPom(PomType type, Guid pomID, Guid ownderId, int x, int y, bool fed)
        => new()
        {
            Fed = fed,
            Type = type,
            X = x,
            Y = y,
            OwnerId = ownderId,
            PomId = pomID
        };

    [Fact]
    public async Task StartAsync_PomFlees_WhenFleeChanceIs100Percent()
    {
        // Arrange
        _mockSession.Object.MatchConfig.Match.PomFleeChance = 1.0f;

        var pom1 = CreateTestPom(PomType.FIRE, Guid.NewGuid(), _player1.Client.PlayerId, 0, 0, false);
        var pom2 = CreateTestPom(PomType.WATER, Guid.NewGuid(), _player1.Client.PlayerId, 0, 0, true);

        _ingame.Board.AddPom(pom1);
        _ingame.Board.AddPom(pom2);
        pom1.IsNewThisRound = false;
        pom2.IsNewThisRound = false;
        pom1.Fed = false;
        pom2.Fed = true;

        var endPhase = new EndPhase(_ingame, _mockSession.Object);

        // Act
        await endPhase.StartAsync(1);

        // Assert
        Assert.Single(_ingame.Board.AllPoms);
        Assert.DoesNotContain(pom1, _ingame.Board.AllPoms);
    }

    [Fact]
    public async Task StartAsync_PomSurvives_WhenFleeChanceIs0Percent()
    {
        // Arrange
        _mockSession.Object.MatchConfig.Match.PomFleeChance = 0f;

        var pom1 = CreateTestPom(PomType.FIRE, Guid.NewGuid(), _player1.Client.PlayerId, 0, 0, false);
        var pom2 = CreateTestPom(PomType.WATER, Guid.NewGuid(), _player1.Client.PlayerId, 0, 0, true);

        _ingame.Board.AddPom(pom1);
        _ingame.Board.AddPom(pom2);
        pom1.IsNewThisRound = false;
        pom2.IsNewThisRound = false;
        pom1.Fed = false;
        pom2.Fed = true;

        var endPhase = new EndPhase(_ingame, _mockSession.Object);

        // Act
        await endPhase.StartAsync(1);

        // Assert
        Assert.Equal(2, _ingame.Board.AllPoms.Count());
        Assert.Contains(pom1, _ingame.Board.AllPoms);
        Assert.Contains(pom2, _ingame.Board.AllPoms);
    }

    [Fact]
    public async Task StartAsync_NewPomDoesNotFlee_EvenIfUnfed()
    {
        // Arrange
        _mockSession.Object.MatchConfig.Match.PomFleeChance = 1.0f;

        var pom1 = CreateTestPom(PomType.FIRE, Guid.NewGuid(), _player1.Client.PlayerId, 0, 0, false);
        _ingame.Board.AddPom(pom1);
        pom1.Fed = false;

        var endPhase = new EndPhase(_ingame, _mockSession.Object);

        // Act
        await endPhase.StartAsync(1);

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
        var ingamePlayers = (System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>)field.GetValue(_ingame)!;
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
}
