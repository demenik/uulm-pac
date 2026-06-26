using System.Collections.Concurrent;
using System.Reflection;
using PomomonServer.Ingame;
using PomomonShared.Models;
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
        var advanceMethod = type.GetMethod(
            "AdvanceToNextPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.NotNull(advanceMethod);

        // Transition logic test
        // Starts with SUPPLY (from HandleGameStarted)
        await ingame.TransitionToPhase(PhaseType.SUPPLY_PHASE);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase2 = ingame.CurrentPhase;
        Assert.NotNull(phase2);
        Assert.Equal(PhaseType.PLACEMENT_PHASE, phase2.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase3 = ingame.CurrentPhase;
        Assert.NotNull(phase3);
        Assert.Equal(PhaseType.MOVEMENT_PHASE, phase3.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase4 = ingame.CurrentPhase;
        Assert.NotNull(phase4);
        Assert.Equal(PhaseType.FIGHT_PHASE, phase4.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase5 = ingame.CurrentPhase;
        Assert.NotNull(phase5);
        Assert.Equal(PhaseType.END_PHASE, phase5.Type);

        await (Task)advanceMethod.Invoke(ingame, null)!;
        var phase6 = ingame.CurrentPhase;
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

        var mockPhase = new MockPhase(ingame, session, PhaseType.SUPPLY_PHASE)
        {
            HandledResult = true,
        };
        ingame.CurrentPhase = mockPhase;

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
        var advanceMethod = type.GetMethod(
            "AdvanceToNextPhase",
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.NotNull(advanceMethod);

        ingame.CurrentRound = 1;
        await ingame.TransitionToPhase(PhaseType.END_PHASE);

        // Act
        await (Task)advanceMethod.Invoke(ingame, null)!;

        // Assert
        Assert.Equal(2, ingame.CurrentRound);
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
    public async Task LeaveSession_Ingame_SendsHelloClientAndBroadcastsPlayerInfo()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);

        var sessionIngameField = typeof(Session).GetField(
            "_ingame",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        sessionIngameField!.SetValue(session, ingame);

        var socket1 = new FakeWebSocket();
        var client1 = Helpers.CreateTestConnectedClient(
            sessionId: session.Id,
            name: "Ash",
            role: PlayerRole.PLAYER,
            socket: socket1
        );
        await session.AddPlayerAsync(client1);

        var socket2Id = Guid.NewGuid();
        var socket2 = new FakeWebSocket();
        var client2 = Helpers.CreateTestConnectedClient(
            playerId: socket2Id,
            sessionId: session.Id,
            name: "Misty",
            role: PlayerRole.PLAYER,
            socket: socket2
        );
        await session.AddPlayerAsync(client2);
        await session.StartGame();

        // Clear previous messages sent during start game
        socket1.ClearSentMessages();
        socket2.ClearSentMessages();

        // Act - Misty leaves session
        socket2.AddReceiveMessage(new LeaveSessionData().UncheckedToMessage().ToJson());
        await client2.ListenAsync();

        // Assert
        // Misty should have received HELLO_CLIENT
        var lastSocket2Msg = socket2.SentMessages.Last();
        Assert.Contains("HELLO_CLIENT", lastSocket2Msg);

        // Socket remains open
        Assert.Equal(System.Net.WebSockets.WebSocketState.Open, socket2.State);

        // Ash should have received PLAYER_INFO broadcast
        var lastSocket1Msg = socket1.SentMessages.Last();
        Assert.Contains("PLAYER_INFO", lastSocket1Msg);

        var playerInfo = (PlayerInfoData)lastSocket1Msg.UncheckedParseMessage().Payload;
        Assert.True(playerInfo.GameRunning);

        // Misty should be eliminated Ingame
        Assert.True(ingame.GetPlayer(socket2Id)!.IsEliminated);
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

        // Verify GameState contains both players (including the eliminated player)
        var method = typeof(IngameClass).GetMethod("GetCurrentGameState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var gameState = (GameStateData)method!.Invoke(ingame, null)!;
        Assert.Equal(2, gameState.Players.Count);
        Assert.Contains(gameState.Players, p => p.PlayerId == player1Id);
        Assert.Contains(gameState.Players, p => p.PlayerId == player2Id);
    }

    [Fact]
    public async Task DisconnectAllPlayerAndDeleteSession_DisconnectsPlayersAndResetsSession()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        var socket = new FakeWebSocket();
        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: session.Id,
            name: "Ash",
            role: PlayerRole.PLAYER,
            socket: socket
        );
        await session.AddPlayerAsync(client);
        await session.StartGame();
        Assert.True(session.IsGameRunning);

        // Act
        await ingame.DisconnectAllPlayerAndDeleteSession();

        // Assert
        Assert.Equal(System.Net.WebSockets.WebSocketState.Closed, socket.State);
        Assert.False(session.IsGameRunning);
        Assert.Empty(session.Players);
    }

    [Fact]
    public async Task TransitionToPhase_ReturnsEarly_WhenAlreadyInPhase()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new TestableIngameClass(session);
        await ingame.TransitionToPhase(PhaseType.SUPPLY_PHASE);
        var firstPhase = ingame.CurrentPhase;

        // Act
        await ingame.TransitionToPhase(PhaseType.SUPPLY_PHASE);

        // Assert
        Assert.Same(firstPhase, ingame.CurrentPhase);
    }

    [Fact]
    public void StartPhaseTimer_CalculatesExpectedEnd_WhenNotProvided()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        // Act
        ingame.StartPhaseTimer(1000);

        // Assert
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Assert.True(ingame.PhaseExpectedEnd >= now + 900 && ingame.PhaseExpectedEnd <= now + 1100);
    }

    [Fact]
    public async Task HandlePlayerReconnected_AddsNewPlayer_WhenNotFound()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);
        var playerId = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(playerId, session.Id, "NewPlayer", PlayerRole.PLAYER);

        // Act
        await ingame.HandlePlayerReconnected(client);

        // Assert
        var player = ingame.GetPlayer(playerId);
        Assert.NotNull(player);
        Assert.Equal("NewPlayer", player.Client.Name);
    }

    [Fact]
    public async Task PlayerSentMessage_Throws_WhenPaused()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        // Use reflection to set private set property
        var field = typeof(PauseManager).GetProperty("IsPaused", BindingFlags.Public | BindingFlags.Instance);
        field!.SetValue(ingame.PauseManager, true);

        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: session.Id,
            name: "P1",
            role: PlayerRole.PLAYER
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => ingame.PlayerSentMessage(client, new ReadyData()));
        Assert.Equal(ErrorCode.CANT_DO_ACTION_WHILE_PAUSED, ex.ErrorCode);
    }

    [Fact]
    public async Task PlayerSentMessage_Throws_WhenActionWindowClosed()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        // Set ActionExpectedEnd in the past
        var field = typeof(IngameClass).GetProperty("ActionExpectedEnd", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        field!.SetValue(ingame, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 1000);

        var client = Helpers.CreateTestConnectedClient(
            playerId: Guid.NewGuid(),
            sessionId: session.Id,
            name: "P1",
            role: PlayerRole.PLAYER
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => ingame.PlayerSentMessage(client, new ReadyData()));
        Assert.Equal(ErrorCode.FORBIDDEN_PHASE_ACTION, ex.ErrorCode);
        Assert.Contains("action window", ex.Message);
    }

    [Fact]
    public async Task PlayerSentMessage_Throws_ForSpectator()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        // Ensure action window is open
        var actionEndField = typeof(IngameClass).GetProperty("ActionExpectedEnd", BindingFlags.Public | BindingFlags.Instance);
        actionEndField!.SetValue(ingame, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 10000);

        var client = Helpers.CreateTestConnectedClient(Guid.NewGuid(), session.Id, "Spec", PlayerRole.SPECTATOR);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => ingame.PlayerSentMessage(client, new ReadyData()));
        Assert.Equal(ErrorCode.SPECTATOR_CANT_SUBMIT_ACTION, ex.ErrorCode);
    }

    [Fact]
    public async Task PlayerSentMessage_Throws_ForEliminatedPlayer()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        // Ensure action window is open
        var actionEndField = typeof(IngameClass).GetProperty("ActionExpectedEnd", BindingFlags.Public | BindingFlags.Instance);
        actionEndField!.SetValue(ingame, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 10000);

        var playerId = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(playerId, session.Id, "P1", PlayerRole.PLAYER);

        await ingame.HandlePlayerReconnected(client);
        await ingame.HandlePlayerLeft(playerId);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ProtocolViolationException>(() => ingame.PlayerSentMessage(client, new ReadyData()));
        Assert.Equal(ErrorCode.FORBIDDEN_PHASE_ACTION, ex.ErrorCode);
        Assert.Contains("Eliminated", ex.Message);
    }

    [Fact]
    public async Task AdvanceToNextPhase_HandlesNullCurrentPhase()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);
        var advanceMethod = typeof(IngameClass).GetMethod("AdvanceToNextPhase", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        await (Task)advanceMethod!.Invoke(ingame, null)!;

        // Assert
        Assert.Null(ingame.CurrentPhase);
    }

    [Fact]
    public void TeamZ_CorrectlyReadFromConfig()
    {
        // Arrange
        var json = @"{
            ""blastOffRound"": 6,
            ""kidnappingFactor"": 0.42,
            ""match"": {
                ""maxRounds"": 20,
                ""maxStrikes"": 3,
                ""pomFleeChance"": 0.25,
                ""arenaExtraHunger"": 2,
                ""pomsToCaptureTile"": {
                    ""NORMAL"": 5,
                    ""BERRYFARM"": 7,
                    ""ARENA"": 7
                },
                ""maxPoms"": {
                    ""NORMAL"": 6,
                    ""BERRYFARM"": 8,
                    ""ARENA"": 8
                }
            },
            ""durations"": {
                ""lobby"": 30000,
                ""supply"": 60000,
                ""supplyAnimation"": 20000,
                ""place"": 90000,
                ""placeAnimation"": 30000,
                ""move"": 60000,
                ""moveAnimation"": 20000,
                ""fighting"": 60000,
                ""fightingAnimation"": 20000,
                ""end"": 60000,
                ""endAnimation"": 20000
            },
            ""economy"": {
                ""start"": {
                    ""berries"": 50,
                    ""poms"": {
                        ""WATER"": 2,
                        ""PLANT"": 2,
                        ""FIRE"": 2
                    }
                },
                ""income"": {
                    ""tile"": 10,
                    ""farmBonus"": 5
                },
                ""cost"": {
                    ""waterRoutes"": 5
                }
            },
            ""poms"": {
                ""WATER"": { ""cost"": 2, ""hunger"": 1, ""energy"": 4, ""strength"": 5 },
                ""PLANT"": { ""cost"": 3, ""hunger"": 2, ""energy"": 5, ""strength"": 6 },
                ""FIRE"": { ""cost"": 4, ""hunger"": 3, ""energy"": 6, ""strength"": 7 }
            },
            ""battles"": {
                ""calculationConstants"": {
                    ""efficiency"": {
                        ""advantage"": 1.25,
                        ""disadvantage"": 0.85
                    },
                    ""terrain"": {
                        ""unique"": 1.3,
                        ""shared"": 1.15
                    },
                    ""defenderBonus"": 1.1,
                    ""dominanceFactor"": 0.7,
                    ""winnerFactor"": 0.6,
                    ""loserFactor"": 0.75,
                    ""battleIntensity"": 0.9
                }
            }
        }";

        // Act
        var config = PomomonServer.Services.MatchConfigValidator.ParseAndValidate(json);

        // Assert
        Assert.Equal(6, config.BlastOffRound);
        Assert.Equal(0.42f, config.KidnappingFactor);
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

        public override bool HasSubmittedAction(Guid playerId) => true;
    }
}
