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
        var ingame = new TestableIngameClass(session);

        var ingameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        ingameField!.SetValue(session, ingame);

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

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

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

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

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

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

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

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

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
        await ingame.TransitionToPhase(PhaseType.PLACEMENT_PHASE);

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

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();

        await session.AddPlayerAsync(
            Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER)
        );
        await session.AddPlayerAsync(
            Helpers.CreateTestConnectedClient(p2Id, session.Id, "P2", PlayerRole.PLAYER)
        );

        // Act
        await session.StartGame();

        // Assert
        Assert.Equal(1, ingame.Board.GetTerritoryCount(p1Id));
        Assert.Equal(1, ingame.Board.GetTerritoryCount(p2Id));
    }

    [Fact]
    public async Task HandleGameStarted_DistributesResourcesCorrectly()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        var session = new Session(Guid.NewGuid(), matchConfig, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var p1Id = Guid.NewGuid();

        await session.AddPlayerAsync(
            Helpers.CreateTestConnectedClient(p1Id, session.Id, "P1", PlayerRole.PLAYER)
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

    [Fact]
    public void GetChangedTerritories_ReturnsChange_WhenStrongestTeamMeetsThresholdAndOwnerDiffers()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var strongestOwner = Guid.NewGuid();
        var previousOwner = Guid.NewGuid();

        ingame.Board.GetOrCreateTerritory(2, 0).OwnerPlayerId = previousOwner;
        AddPoms(ingame, strongestOwner, 2, 0, 4);
        AddPoms(ingame, previousOwner, 2, 0, 1);

        // Act
        var changed = ingame.GetChangedTerritories();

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
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();

        ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = Guid.NewGuid();
        AddPoms(ingame, ownerA, 1, 1, 2);
        AddPoms(ingame, ownerB, 1, 1, 2);

        // Act
        var changed = ingame.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void GetChangedTerritories_ReturnsNoChange_WhenStrongestTeamBelowThreshold()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var strongestOwner = Guid.NewGuid();
        var previousOwner = Guid.NewGuid();

        ingame.Board.GetOrCreateTerritory(0, 1).OwnerPlayerId = previousOwner;
        AddPoms(ingame, strongestOwner, 0, 1, 3);
        AddPoms(ingame, previousOwner, 0, 1, 1);

        // Act
        var changed = ingame.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void GetChangedTerritories_ReturnsNoChange_WhenOwnerAlreadyStrongest()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var currentOwner = Guid.NewGuid();
        var otherOwner = Guid.NewGuid();

        ingame.Board.GetOrCreateTerritory(1, 0).OwnerPlayerId = currentOwner;
        AddPoms(ingame, currentOwner, 1, 0, 3);
        AddPoms(ingame, otherOwner, 1, 0, 1);

        // Act
        var changed = ingame.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void GetChangedTerritories_SkipsTerritory_WhenTileMapHasNoEntry()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        matchConfig.Match.PomsToCaptureTile[TileType.NORMAL] = 1;

        var session = new Session(Guid.NewGuid(), matchConfig, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var strongestOwner = Guid.NewGuid();
        var previousOwner = Guid.NewGuid();

        ingame.Board.GetOrCreateTerritory(99, 99).OwnerPlayerId = previousOwner;
        AddPoms(ingame, strongestOwner, 99, 99, 2);

        // Act
        var changed = ingame.GetChangedTerritories();

        // Assert
        Assert.Empty(changed);
    }

    [Fact]
    public void ApplyTerritoryOwnershipChanges_UpdatesOwners_AndCreatesMissingTerritory_AndSavesSnapshot()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var existingOwner = Guid.NewGuid();
        var updatedOwner = Guid.NewGuid();
        var newTerritoryOwner = Guid.NewGuid();

        ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId = existingOwner;
        var historyBefore = ingame.RoundHistory.Count;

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
        ingame.ApplyTerritoryOwnershipChanges(changes);
        ingame.SaveRoundSnapshot();

        // Assert
        Assert.Equal(updatedOwner, ingame.Board.GetOrCreateTerritory(0, 0).OwnerPlayerId);
        Assert.Equal(newTerritoryOwner, ingame.Board.GetOrCreateTerritory(2, 0).OwnerPlayerId);
        Assert.Equal(historyBefore + 1, ingame.RoundHistory.Count);

        var roundStats = ingame.RoundHistory.Values.Last();
        // Since Participants list might be empty in these simple Arrange steps, we should check what's actually there.
    }

    [Fact]
    public void ApplyTerritoryOwnershipChanges_WithEmptyList_StillSavesSnapshot()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        ingame.Board.GetOrCreateTerritory(1, 1).OwnerPlayerId = Guid.NewGuid();
        var historyBefore = ingame.RoundHistory.Count;

        // Act
        ingame.ApplyTerritoryOwnershipChanges([]);
        ingame.SaveRoundSnapshot();

        // Assert
        Assert.Equal(historyBefore + 1, ingame.RoundHistory.Count);
    }

    [Fact]
    public void GetPlayer_ReturnsCorrectPlayer_WhenPlayerExists()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var player1Id = Guid.NewGuid();
        var player2Id = Guid.NewGuid();

        var player1Client = Helpers.CreateTestConnectedClient(
            player1Id,
            session.Id,
            "P1",
            PlayerRole.PLAYER
        );
        var player2Client = Helpers.CreateTestConnectedClient(
            player2Id,
            session.Id,
            "P2",
            PlayerRole.PLAYER
        );

        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var ingamePlayers =
            (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;
        ingamePlayers.TryAdd(player1Id, new IngamePlayer(player1Client));
        ingamePlayers.TryAdd(player2Id, new IngamePlayer(player2Client));

        // Act
        var foundPlayer1 = ingame.GetPlayer(player1Id);
        var foundPlayer2 = ingame.GetPlayer(player2Id);

        // Assert
        Assert.NotNull(foundPlayer1);
        Assert.Equal(player1Id, foundPlayer1.Client.PlayerId);
        Assert.NotNull(foundPlayer2);
        Assert.Equal(player2Id, foundPlayer2.Client.PlayerId);
    }

    [Fact]
    public void GetPlayer_ReturnsNull_WhenPlayerDoesNotExist()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var nonExistentPlayerId = Guid.NewGuid();

        // Act
        var foundPlayer = ingame.GetPlayer(nonExistentPlayerId);

        // Assert
        Assert.Null(foundPlayer);
    }

    [Fact]
    public async Task HandlePlayerLeft_MarksPlayerAsEliminated()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var playerId = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId,
            session.Id,
            "P1",
            PlayerRole.PLAYER
        );
        await session.AddPlayerAsync(client);
        await session.StartGame();

        var player = ingame.GetPlayer(playerId);
        Assert.NotNull(player);
        Assert.False(player.IsEliminated);

        // Act
        await ingame.HandlePlayerLeft(playerId);

        // Assert
        Assert.True(player.IsEliminated);
    }

    [Fact]
    public async Task Participants_ExcludesEliminatedPlayers_AllParticipantsIncludesAll()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var player1Id = Guid.NewGuid();
        var player2Id = Guid.NewGuid();

        await session.AddPlayerAsync(
            Helpers.CreateTestConnectedClient(player1Id, session.Id, "P1", PlayerRole.PLAYER)
        );
        await session.AddPlayerAsync(
            Helpers.CreateTestConnectedClient(player2Id, session.Id, "P2", PlayerRole.PLAYER)
        );
        await session.StartGame();

        // Act - Eliminate player2
        await ingame.HandlePlayerLeft(player2Id);

        // Assert
        Assert.Equal(2, ingame.AllParticipants.Count()); // All players, including eliminated
        Assert.Single(ingame.Participants); // Only active players

        Assert.Contains(ingame.AllParticipants, p => p.Client.PlayerId == player1Id);
        Assert.Contains(ingame.AllParticipants, p => p.Client.PlayerId == player2Id);
        Assert.True(ingame.GetPlayer(player2Id)!.IsEliminated);

        Assert.Contains(ingame.Participants, p => p.Client.PlayerId == player1Id);
        Assert.DoesNotContain(ingame.Participants, p => p.Client.PlayerId == player2Id);
    }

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
}
