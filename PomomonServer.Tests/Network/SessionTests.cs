using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class SessionTests
    {
        [Fact]
        public void Constructor_InitializesPropertiesCorrectly()
        {
            // Arrange
            var id = Guid.NewGuid();
            var boardConfig = BoardConfig.Default;

            // Act
            var session = new Session(id, MatchConfig.Default, boardConfig, 10);

            // Assert
            Assert.Equal(id, session.Id);
            Assert.Equal(10, session.MessageLimitPerSecond);
            Assert.False(session.IsGameRunning);
            Assert.Equal(0, session.ConnectedPlayersCount);
        }

        [Fact]
        public async Task AddPlayerAsync_AddsPlayerSuccessfully()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var client = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );

            // Act
            var result = await session.AddPlayerAsync(client);

            // Assert
            Assert.Null(result);
            Assert.Contains(client, session.Players);
        }

        [Fact]
        public async Task AddPlayerAsync_WhenGameIsRunning_ReturnsError()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            session.IsGameRunning = true;

            var client = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Brock",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );

            // Act
            var result = await session.AddPlayerAsync(client);

            // Assert
            Assert.Equal(ErrorCode.GAME_ALREADY_RUNNING, result);
            Assert.DoesNotContain(client, session.Players);
        }

        [Fact]
        public async Task RemovePlayerAsync_RemovesPlayerFromSession()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var clientId = Guid.NewGuid();
            var client = Helpers.CreateTestConnectedClient(
                playerId: clientId,
                sessionId: session.Id,
                name: "Gary",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );

            await session.AddPlayerAsync(client);

            // Act
            await session.RemovePlayerAsync(clientId);

            // Assert
            Assert.DoesNotContain(client, session.Players);
        }

        [Fact]
        public async Task AddPlayerAsync_WithDuplicateName_ReturnsFalse()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var client1 = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );
            var client2 = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "ASH",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );

            await session.AddPlayerAsync(client1);

            // Act
            var result = await session.AddPlayerAsync(client2);

            // Assert
            Assert.Equal(ErrorCode.NAME_ALREADY_TAKEN, result);
            Assert.Single(session.Players);
        }

        [Fact]
        public async Task AddPlayerAsync_SpectatorCanJoinWhenSessionFull()
        {
            // Arrange
            var board = new BoardConfig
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
                },
                WaterRoutes = new List<List<Coordinate>>(),
            };
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, board, 10);
            var player = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );
            var spectator = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Misty",
                role: PlayerRole.SPECTATOR,
                socket: new FakeWebSocket()
            );

            await session.AddPlayerAsync(player);

            // Act
            var result = await session.AddPlayerAsync(spectator);

            // Assert
            Assert.Null(result);
            Assert.Equal(2, session.Players.Count);
        }

        [Fact]
        public async Task Reset_ClearsGameRunningAndInternalState()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var client = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: new FakeWebSocket()
            );
            await session.AddPlayerAsync(client);
            await session.StartGame();
            Assert.True(session.IsGameRunning);

            // Act
            session.Reset();

            // Assert
            Assert.False(session.IsGameRunning);

            // Reflection to check internal state of private fields _lobby and _ingame
            var lobbyField = typeof(Session).GetField(
                "_lobby",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            var ingameField = typeof(Session).GetField(
                "_ingame",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );

            var lobby = lobbyField!.GetValue(session);
            var ingame = ingameField!.GetValue(session);

            // Verify Lobby is empty
            var lobbyPlayersField = lobby!
                .GetType()
                .GetField(
                    "_lobbyPlayers",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                );
            var lobbyPlayers = (System.Collections.IDictionary)lobbyPlayersField!.GetValue(lobby)!;
            Assert.Empty(lobbyPlayers);

            // Verify Ingame is empty
            var ingamePlayersField = ingame!
                .GetType()
                .GetField(
                    "_ingamePlayers",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                );
            var ingamePlayers = (System.Collections.IDictionary)ingamePlayersField!.GetValue(ingame)!;
            Assert.Empty(ingamePlayers);
        }
    }
}
