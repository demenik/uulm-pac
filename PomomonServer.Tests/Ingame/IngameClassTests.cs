using System.Collections.Concurrent;
using System.Reflection;
using PomomonServer.Ingame;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

public class IngameClassTests
{
    [Fact]
    public async Task HandleGameStarted_InitializesPlayersAndStartsSupplyPhase()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        _ = new TestableIngameClass(session);

        var socket = new FakeWebSocket();
        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: session.Id,
            name: "Player1",
            role: PlayerRole.PLAYER,
            socket: socket
        );
        await session.AddPlayerAsync(client);

        // Act
        await session.StartGame();

        // Assert
        Assert.Contains(
            socket.SentMessages,
            m => m.Contains("PHASE_START") && m.Contains("SUPPLY_PHASE")
        );
    }

    [Fact]
    public async Task AdvanceToNextPhase_FollowsCorrectSequence()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var type = typeof(IngameClass);
        var currentPhaseField = type.GetField(
            "_currentPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var advanceMethod = type.GetMethod(
            "AdvanceToNextPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.NotNull(currentPhaseField);
        Assert.NotNull(advanceMethod);

        // Transition logic test
        // Starts with SUPPLY (from HandleGameStarted)
        await ingame.TransitionToPhase(PhaseType.SUPPLY_PHASE);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase2 = (IngamePhase?)currentPhaseField.GetValue(ingame);
        Assert.NotNull(phase2);
        Assert.Equal(PhaseType.PLACEMENT_PHASE, phase2.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase3 = (IngamePhase?)currentPhaseField.GetValue(ingame);
        Assert.NotNull(phase3);
        Assert.Equal(PhaseType.MOVEMENT_PHASE, phase3.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase4 = (IngamePhase?)currentPhaseField.GetValue(ingame);
        Assert.NotNull(phase4);
        Assert.Equal(PhaseType.FIGHT_PHASE, phase4.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase5 = (IngamePhase?)currentPhaseField.GetValue(ingame);
        Assert.NotNull(phase5);
        Assert.Equal(PhaseType.END_PHASE, phase5.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase6 = (IngamePhase?)currentPhaseField.GetValue(ingame);
        Assert.NotNull(phase6);
        Assert.Equal(PhaseType.SUPPLY_PHASE, phase6.Type);
    }

    [Fact]
    public async Task PlayerSentMessage_ForwardsToPhase()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);
        var socket = new FakeWebSocket();
        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: session.Id,
            name: "P1",
            role: PlayerRole.PLAYER,
            socket: socket
        );

        await session.AddPlayerAsync(client);
        await session.StartGame();

        var currentPhaseField = typeof(IngameClass).GetField(
            "_currentPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        Assert.NotNull(currentPhaseField);

        var mockPhase = new MockPhase(ingame, session, PhaseType.SUPPLY_PHASE)
        {
            HandledResult = true,
        };
        currentPhaseField.SetValue(ingame, mockPhase);

        // Act
        var msg = new ReadyData { Ready = true }
            .UncheckedToMessage()
            .ToJson();
        socket.AddReceiveMessage(msg);
        await client.ListenAsync();

        // Assert
        Assert.True(mockPhase.WasCalled);
    }

    [Fact]
    public async Task RoundIncrements_AfterEndPhase()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var type = typeof(IngameClass);
        var currentRoundField = type.GetField(
            "_currentRound",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var currentPhaseField = type.GetField(
            "_currentPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var advanceMethod = type.GetMethod(
            "AdvanceToNextPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.NotNull(currentRoundField);
        Assert.NotNull(currentPhaseField);
        Assert.NotNull(advanceMethod);

        currentRoundField.SetValue(ingame, 1);
        await ingame.TransitionToPhase(PhaseType.END_PHASE);

        // Act
        await (Task)advanceMethod.Invoke(ingame, null)!;

        // Assert
        var round = (int)currentRoundField.GetValue(ingame)!;
        Assert.Equal(2, round);
    }

    [Fact]
    public async Task GamestateBroadcast_WithSpectators()
    {
        //Arrange
        var socketP1 = new FakeWebSocket();
        var socketP2 = new FakeWebSocket();
        var socketS1 = new FakeWebSocket();

        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionManager = Helpers.CreateTestSessionManager();
        var player1 = new ConnectedClient(
            Guid.NewGuid(),
            session.Id,
            "Player1",
            PlayerRole.PLAYER,
            socketP1,
            sessionManager
        );
        var player2 = new ConnectedClient(
            Guid.NewGuid(),
            session.Id,
            "Player2",
            PlayerRole.PLAYER,
            socketP2,
            sessionManager
        );
        var spectator1 = new ConnectedClient(
            Guid.NewGuid(),
            session.Id,
            "Spectator1",
            PlayerRole.SPECTATOR,
            socketS1,
            sessionManager
        );

        await session.AddPlayerAsync(player1);
        await session.AddPlayerAsync(player2);
        await session.AddPlayerAsync(spectator1);

        await session.StartGame(); // SUPPLY_PHASE

        socketP1.ClearSentMessages();
        socketP2.ClearSentMessages();
        socketS1.ClearSentMessages();

        //Act
        await ingame.TransitionToPhase(PhaseType.PLACEMENT_PHASE, false);

        //Assert

        Assert.Contains(socketP1.SentMessages, m => m.Contains("GAMESTATE"));
        Assert.Contains(socketP2.SentMessages, m => m.Contains("GAMESTATE"));

        Assert.Contains(socketS1.SentMessages, m => m.Contains("GAMESTATE"));
        Assert.Contains(socketS1.SentMessages, m => m.Contains("PHASE_START"));

        var gameStateMsg = socketP1.SentMessages.First(m => m.Contains("GAMESTATE"));
        Assert.Contains(player1.PlayerId.ToString(), gameStateMsg);
        Assert.Contains(player2.PlayerId.ToString(), gameStateMsg);
        Assert.DoesNotContain(spectator1.PlayerId.ToString(), gameStateMsg);

        Assert.Contains("\"ownerId\"", gameStateMsg);
        Assert.Contains(player1.PlayerId.ToString(), gameStateMsg);
        Assert.Contains(player2.PlayerId.ToString(), gameStateMsg);
    }

    [Fact]
    public async Task HandleGameStarted_DistributesStartTerritoriesCorrectly()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);
        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        await session.AddPlayerAsync(
            new ConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER, new FakeWebSocket())
        );
        await session.AddPlayerAsync(
            new ConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER, new FakeWebSocket())
        );

        // Act
        await session.StartGame();

        // Assert
        Assert.Equal(1, ingame.GetTerritoryCount(p1Id));
        Assert.Equal(1, ingame.GetTerritoryCount(p2Id));
    }

    [Fact]
    public async Task HandleGameStarted_DistributesResourcesCorrectly()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        var session = new Session(Guid.NewGuid(), matchConfig, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);
        var p1Id = Guid.NewGuid();

        await session.AddPlayerAsync(
            new ConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER, new FakeWebSocket())
        );

        // Act
        await session.StartGame();

        // Assert
        var player =
            typeof(IngameClass)
                .GetField("_ingamePlayers", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(ingame) as ConcurrentDictionary<Guid, IngamePlayer>;

        Assert.NotNull(player);
        Assert.True(player.TryGetValue(p1Id, out var ingamePlayer));
        Assert.Equal(matchConfig.Economy.Start.Berries, ingamePlayer.Berries);

        var expectedPomCount = matchConfig.Economy.Start.Poms.Values.Sum();
        Assert.Equal(expectedPomCount, ingame.Poms.Count(p => p.OwnerId == p1Id));

        // Verify Poms are in the starting territory
        var territory = ingame.Board.Territories.Values.FirstOrDefault(t =>
            t.OwnerPlayerId == p1Id
        );
        Assert.NotNull(territory);
        Assert.Equal(expectedPomCount, territory.Teams[p1Id].TotalCount);
    }

    // TODO: Once the phases are implemented, update this factory to return real phase instances.
    private class TestableIngameClass : IngameClass
    {
        private readonly Session _session;

        public TestableIngameClass(Session session)
            : base(session)
        {
            _session = session;
        }

        protected override IngamePhase CreatePhaseInstance(PhaseType type)
        {
            return new MockPhase(this, _session, type);
        }
    }

    // TODO: This mock provides test-only properties like 'WasCalled'. When moving to real phases,
    // either update the tests to check session state changes or replace this with a proper mock
    // framework setup for the concrete types.
    private class MockPhase : IngamePhase
    {
        public override PhaseType Type { get; }
        public bool WasCalled { get; private set; }
        public bool HandledResult { get; set; }

        public MockPhase(IngameClass ingame, Session session, PhaseType type)
            : base(ingame, session)
        {
            Type = type;
        }

        public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
        {
            WasCalled = true;
            return Task.FromResult(HandledResult);
        }
    }
}
