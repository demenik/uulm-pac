using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Lobby
{
    public class LobbyClassTests
    {
        private BoardConfig CreateTwoPlayerBoard()
        {
            return new BoardConfig
            {
                Tiles = new List<Tile>
                {
                    new Tile
                    {
                        X = 0,
                        Y = 0,
                        Type = TileType.STARTFIELD,
                        Terrain = TerrainType.SAVANNA,
                    },
                    new Tile
                    {
                        X = 1,
                        Y = 1,
                        Type = TileType.STARTFIELD,
                        Terrain = TerrainType.SAVANNA,
                    },
                },
                WaterRoutes = new List<List<Coordinate>>(),
            };
        }

        [Fact]
        public async Task AddPlayerAsync_BroadcastsLobbyStateToAllClients()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );

            // Act
            await session.AddPlayerAsync(client1);
            await session.AddPlayerAsync(client2);

            // Assert
            Assert.Equal(2, socket1.SentMessages.Count);
            Assert.Single(socket2.SentMessages);

            var lastMessage = socket1.SentMessages.Last();
            Assert.Contains("PLAYER_INFO", lastMessage);
            Assert.Contains("Ash", lastMessage);
            Assert.Contains("Misty", lastMessage);
        }

        [Fact]
        public async Task RemovePlayerAsync_BroadcastsLobbyStateToRemainingClients()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );

            var socket2 = new FakeWebSocket();
            var client2Id = Guid.NewGuid();
            var client2 = Helpers.CreateTestConnectedClient(
                playerId: client2Id,
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );

            await session.AddPlayerAsync(client1);
            await session.AddPlayerAsync(client2);
            socket1.ClearSentMessages();

            // Act
            await session.RemovePlayerAsync(client2Id);

            // Assert
            Assert.Single(socket1.SentMessages);
            var lastMessage = socket1.SentMessages.Last();
            Assert.Contains("PLAYER_INFO", lastMessage);
            Assert.DoesNotContain("Misty", lastMessage);
        }

        [Fact]
        public async Task ReconnectPlayerAsync_BroadcastsLobbyStateToAllClients()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            var newSocket1 = new FakeWebSocket();
            var reconnectedClient = Helpers.CreateTestConnectedClient(
                playerId: client1.PlayerId,
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: newSocket1
            );

            // Act
            await session.ReconnectPlayerAsync(reconnectedClient);

            // Assert
            Assert.Single(newSocket1.SentMessages);
            Assert.Contains("PLAYER_INFO", newSocket1.SentMessages.First());
        }

        [Fact]
        public async Task CharacterChosen_UpdatesSelectedCharacterAndBroadcasts()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            // Act
            var data = new CharacterChosenData { Character = CharacterType.LUKAS };
            socket1.AddReceiveMessage(data.UncheckedToMessage().ToJson());
            socket1.ClearSentMessages();
            await client1.ListenAsync();

            // Assert
            Assert.Contains(
                socket1.SentMessages,
                m => m.Contains("PLAYER_INFO") && m.Contains("LUKAS")
            );
        }

        [Fact]
        public async Task CharacterChosen_BlocksIfTaken()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );
            await session.AddPlayerAsync(client2);

            // Act
            // Ash picks LUKAS
            var ashPicksLukas = new CharacterChosenData { Character = CharacterType.LUKAS };
            socket1.AddReceiveMessage(ashPicksLukas.UncheckedToMessage().ToJson());
            await client1.ListenAsync();

            // Misty also tries LUKAS
            var mistyPicksLukas = new CharacterChosenData { Character = CharacterType.LUKAS };
            socket2.AddReceiveMessage(mistyPicksLukas.UncheckedToMessage().ToJson());
            socket2.ClearSentMessages();
            await client2.ListenAsync();

            // Assert
            Assert.Contains(
                socket2.SentMessages,
                m => m.Contains("ERROR") && m.Contains("CHARACTER_NOT_AVAILABLE")
            );
        }

        [Fact]
        public async Task CharacterChosen_BlocksIfSpectator()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.SPECTATOR,
                socket: socket
            );
            await session.AddPlayerAsync(client);

            // Act
            var data = new CharacterChosenData { Character = CharacterType.LUKAS };
            socket.AddReceiveMessage(data.UncheckedToMessage().ToJson());
            socket.ClearSentMessages();
            await client.ListenAsync();

            // Assert
            Assert.Contains(
                socket.SentMessages,
                m => m.Contains("ERROR") && m.Contains("SPECTATORS_CANT_PICK_CHARACTERS")
            );
        }

        [Fact]
        public async Task CharacterChosen_BlocksIfAlreadyReady()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket
            );
            await session.AddPlayerAsync(client);

            // Act
            // Pick character then set ready
            socket.AddReceiveMessage(
                new CharacterChosenData { Character = CharacterType.LUKAS }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket.AddReceiveMessage(
                new ReadyData { Ready = true }
                    .UncheckedToMessage()
                    .ToJson()
            );
            await client.ListenAsync();

            // Try to change character
            socket.AddReceiveMessage(
                new CharacterChosenData { Character = CharacterType.RAPHAEL }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket.ClearSentMessages();
            await client.ListenAsync();

            // Assert
            Assert.Contains(
                socket.SentMessages,
                m => m.Contains("ERROR") && m.Contains("PLAYER_ALREADY_READY")
            );
        }

        [Fact]
        public async Task Ready_UpdatesReadyStateAndBroadcasts()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket
            );
            await session.AddPlayerAsync(client);

            // Act
            // Must pick a character first
            socket.AddReceiveMessage(
                new CharacterChosenData { Character = CharacterType.LUKAS }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket.AddReceiveMessage(
                new ReadyData { Ready = true }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket.ClearSentMessages();
            await client.ListenAsync();

            // Assert
            Assert.Contains(
                socket.SentMessages,
                m => m.Contains("PLAYER_INFO") && m.Contains("\"ready\":true")
            );
        }

        [Fact]
        public async Task Ready_BlocksIfNoCharacter()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket
            );
            await session.AddPlayerAsync(client);

            // Act
            socket.AddReceiveMessage(
                new ReadyData { Ready = true }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket.ClearSentMessages();
            await client.ListenAsync();

            // Assert
            Assert.Contains(socket.SentMessages, m => m.Contains("ERROR") && m.Contains("FORBIDDEN_PHASE_ACTION"));
        }

        [Fact]
        public async Task Ready_StartsGameIfAllReady()
        {
            // Arrange
            var session = new Session(
                Guid.NewGuid(),
                MatchConfig.Default,
                CreateTwoPlayerBoard(),
                10
            );
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );
            await session.AddPlayerAsync(client2);

            // Act
            socket1.AddReceiveMessage(
                new CharacterChosenData { Character = CharacterType.LUKAS }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket1.AddReceiveMessage(
                new ReadyData { Ready = true }
                    .UncheckedToMessage()
                    .ToJson()
            );
            await client1.ListenAsync();

            socket2.AddReceiveMessage(
                new CharacterChosenData { Character = CharacterType.RAPHAEL }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket2.AddReceiveMessage(
                new ReadyData { Ready = true }
                    .UncheckedToMessage()
                    .ToJson()
            );
            socket2.ClearSentMessages();
            await client2.ListenAsync();

            // Assert
            Assert.Contains(socket2.SentMessages, m => m.Contains("GAME_START"));
            Assert.True(session.IsGameRunning);
        }

        [Fact]
        public async Task LeaveSession_RemovesPlayerAndResetsTimer()
        {
            // Arrange
            var config = MatchConfig.Default;
            config.Durations.Lobby = 1000;
            var session = new Session(Guid.NewGuid(), config, CreateTwoPlayerBoard(), 10);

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

            // Timer should be started now
            var infoBefore = (PlayerInfoData)
                socket1.SentMessages.Last().UncheckedParseMessage().Payload;
            Assert.NotEqual(0, infoBefore.TimerStart);

            // Act
            socket2.AddReceiveMessage(new LeaveSessionData().UncheckedToMessage().ToJson());
            await client2.ListenAsync();

            // Assert
            // Player 2 should be gone from PlayerInfo broadcasted to Player 1
            var lastMsg = socket1.SentMessages.Last();
            Assert.Contains("PLAYER_INFO", lastMsg);
            Assert.DoesNotContain("Misty", lastMsg);

            // Timer should be reset (0) because only 1 player remains
            var infoAfter = (PlayerInfoData)lastMsg.UncheckedParseMessage().Payload;
            Assert.Equal(0, infoAfter.TimerStart);

            // Socket should remain open
            Assert.Equal(System.Net.WebSockets.WebSocketState.Open, socket2.State);
            var helloMsg = socket2.SentMessages.Last();
            Assert.Contains("HELLO_CLIENT", helloMsg);
        }

        [Fact]
        public async Task LobbyTimer_StartsOnTwoPlayers()
        {
            // Arrange
            var config = MatchConfig.Default;
            config.Durations.Lobby = 1000;
            var session = new Session(Guid.NewGuid(), config, CreateTwoPlayerBoard(), 10);
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );

            // Act - Add first player
            await session.AddPlayerAsync(client1);
            var info1 = (PlayerInfoData)socket1.SentMessages.Last().UncheckedParseMessage().Payload;
            Assert.Equal(0, info1.TimerStart);

            // Add second player
            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );
            await session.AddPlayerAsync(client2);

            // Assert
            var info2 = (PlayerInfoData)socket1.SentMessages.Last().UncheckedParseMessage().Payload;
            Assert.NotEqual(0, info2.TimerStart);
        }

        [Fact]
        public async Task LobbyTimer_AutoStartsGameOnExpiry()
        {
            // Arrange
            var config = MatchConfig.Default;
            config.Durations.Lobby = 50; // Very short for test
            var session = new Session(Guid.NewGuid(), config, CreateTwoPlayerBoard(), 10);

            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );
            await session.AddPlayerAsync(client2);

            // Act
            await Task.Delay(200); // Wait for timer to expire

            // Assert
            Assert.Contains(socket1.SentMessages, m => m.Contains("GAME_START"));
            Assert.True(session.IsGameRunning);
        }

        [Fact]
        public async Task OnTimerExpired_AssignsUniqueRandomCharacters()
        {
            // Arrange
            var config = MatchConfig.Default;
            config.Durations.Lobby = 10;
            var session = new Session(Guid.NewGuid(), config, CreateTwoPlayerBoard(), 10);

            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "P1",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "P2",
                role: PlayerRole.PLAYER,
                socket: socket2
            );
            await session.AddPlayerAsync(client2);

            // P1 picks LUKAS, P2 stays at NONE
            socket1.AddReceiveMessage(
                new CharacterChosenData { Character = CharacterType.LUKAS }
                    .UncheckedToMessage()
                    .ToJson()
            );
            await client1.ListenAsync();

            // Act - wait for timer to trigger OnTimerExpired
            await Task.Delay(150);

            // Assert
            var lastInfoMsg = socket1
                .SentMessages.Select(m => m.UncheckedParseMessage())
                .Where(m => m.Type == MessageType.PLAYER_INFO)
                .Last();

            var info = (PlayerInfoData)lastInfoMsg.Payload;
            var p1Entry = info.Players.First(p => p.PlayerId == client1.PlayerId);
            var p2Entry = info.Players.First(p => p.PlayerId == client2.PlayerId);

            Assert.Equal(CharacterType.LUKAS, p1Entry.Character);
            Assert.NotEqual(CharacterType.NONE, p2Entry.Character);
            Assert.NotEqual(CharacterType.LUKAS, p2Entry.Character);
            Assert.True(p1Entry.Ready);
            Assert.True(p2Entry.Ready);
        }

        [Fact]
        public async Task SpectatorLeave_DoesNotResetTimer()
        {
            // Arrange
            var config = MatchConfig.Default;
            config.Durations.Lobby = 1000;
            var session = new Session(Guid.NewGuid(), config, CreateTwoPlayerBoard(), 10);

            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            await session.AddPlayerAsync(client1);

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: socket2
            );
            await session.AddPlayerAsync(client2);

            // Timer should be started (Not 0)
            var info1 = (PlayerInfoData)
                socket1.SentMessages.Last().UncheckedParseMessage().Payload;
            var timerStart1 = info1.TimerStart;
            Assert.NotEqual(0, timerStart1);

            var spectatorSocket = new FakeWebSocket();
            var spectatorId = Guid.NewGuid();
            var spectator = Helpers.CreateTestConnectedClient(
                playerId: spectatorId,
                sessionId: session.Id,
                name: "Oak",
                role: PlayerRole.SPECTATOR,
                socket: spectatorSocket
            );
            await session.AddPlayerAsync(spectator);

            // Act
            await session.RemovePlayerAsync(spectatorId);

            // Assert
            var lastMsg = socket1.SentMessages.Last();
            var info2 = (PlayerInfoData)lastMsg.UncheckedParseMessage().Payload;
            Assert.Equal(timerStart1, info2.TimerStart);
            Assert.NotEqual(0, info2.TimerStart);
        }
    }
}
