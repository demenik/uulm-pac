using Moq;
using PomomonServer.Ingame;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

public class IngamePhaseBranchTests
{
    private readonly Mock<Session> _mockSession;
    private readonly IngameClass _ingame;
    private readonly Guid _sessionId = Guid.NewGuid();

    public IngamePhaseBranchTests()
    {
        var matchConfig = MatchConfig.Default;
        var boardConfig = new BoardConfig
        {
            Tiles = new List<Tile>(),
            WaterRoutes = new List<List<Coordinate>>(),
        };
        _mockSession = new Mock<Session>(_sessionId, matchConfig, boardConfig, 5);
        _ingame = new IngameClass(_mockSession.Object);
    }

    private class ConcreteIngamePhase : IngamePhase
    {
        public override PhaseType Type { get; }

        public ConcreteIngamePhase(IngameClass ingame, Session session, PhaseType type)
            : base(ingame, session)
        {
            Type = type;
        }

        public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload) =>
            Task.FromResult(false);

        public override bool HasSubmittedAction(Guid playerId) => false;
    }

    [Theory]
    [InlineData(PhaseType.SUPPLY_PHASE)]
    [InlineData(PhaseType.PLACEMENT_PHASE)]
    [InlineData(PhaseType.MOVEMENT_PHASE)]
    [InlineData(PhaseType.FIGHT_PHASE)]
    [InlineData(PhaseType.END_PHASE)]
    public async Task StartAsync_AllPhases_CalculatesTimers(PhaseType type)
    {
        // Arrange
        var phase = new ConcreteIngamePhase(_ingame, _mockSession.Object, type);
        var socket = new FakeWebSocket();
        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: _sessionId,
            socket: socket
        );
        _mockSession.Setup(s => s.BroadcastMessage(It.IsAny<object>())).Returns(Task.CompletedTask);

        // Act
        await phase.StartAsync(1);

        // Assert
        _mockSession.Verify(
            s => s.BroadcastMessage(It.Is<PhaseStartData>(d => d.Phase == type)),
            Times.Once
        );
    }

    [Fact]
    public async Task StartAsync_InvalidPhase_ThrowsException()
    {
        // Arrange
        var phase = new ConcreteIngamePhase(_ingame, _mockSession.Object, (PhaseType)999);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => phase.StartAsync(1));
    }

    [Theory]
    [InlineData(PhaseType.SUPPLY_PHASE)]
    [InlineData(PhaseType.PLACEMENT_PHASE)]
    [InlineData(PhaseType.MOVEMENT_PHASE)]
    [InlineData(PhaseType.FIGHT_PHASE)]
    [InlineData(PhaseType.END_PHASE)]
    public async Task SendFullSyncToClient_AllPhases_SendsCorrectData(PhaseType type)
    {
        // Arrange
        var socket = new FakeWebSocket();
        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: _sessionId,
            socket: socket
        );

        _ingame.CurrentPhase = new ConcreteIngamePhase(_ingame, _mockSession.Object, type);
        _mockSession.Object.IsGameRunning = true;

        // Act
        await _ingame.HandlePlayerJoined(client);

        // Assert
        Assert.Contains(socket.SentMessages, m => m.Contains("\"messageType\":\"GAMESTATE\""));
        Assert.Contains(
            socket.SentMessages,
            m => m.Contains("\"messageType\":\"PHASE_START\"") && m.Contains(type.ToString())
        );
    }

    [Fact]
    public async Task SendFullSyncToClient_InvalidPhase_ThrowsException()
    {
        // Arrange
        var socket = new FakeWebSocket();
        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: _sessionId,
            socket: socket
        );

        _ingame.CurrentPhase = new ConcreteIngamePhase(_ingame, _mockSession.Object, (PhaseType)999);
        _mockSession.Object.IsGameRunning = true;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _ingame.HandlePlayerJoined(client));
    }

    [Fact]
    public async Task HandlePlayerReconnected_AddsPlayerIfNotExists()
    {
        // Arrange
        var socket = new FakeWebSocket();
        var playerId = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId: playerId,
            sessionId: _sessionId,
            socket: socket,
            role: PlayerRole.PLAYER
        );
        _mockSession.Object.IsGameRunning = true;

        // Act
        await _ingame.HandlePlayerReconnected(client);

        // Assert
        var player = _ingame.GetPlayer(playerId);
        Assert.NotNull(player);
        Assert.Equal(playerId, player.Client.PlayerId);
        Assert.Contains(socket.SentMessages, m => m.Contains("\"messageType\":\"GAMESTATE\""));
    }
}
