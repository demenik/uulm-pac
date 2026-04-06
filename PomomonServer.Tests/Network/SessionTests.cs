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
            var client = new ConnectedClient(
                Guid.NewGuid(),
                session.Id,
                "Misty",
                PlayerRole.PLAYER,
                new FakeWebSocket()
            );

            // Act
            bool result = await session.AddPlayerAsync(client);

            // Assert
            Assert.True(result);
            Assert.Contains(client, session.Players);
        }

        [Fact]
        public async Task AddPlayerAsync_WhenGameIsRunning_ReturnsFalse()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            session.IsGameRunning = true;

            var client = new ConnectedClient(
                Guid.NewGuid(),
                session.Id,
                "Brock",
                PlayerRole.PLAYER,
                new FakeWebSocket()
            );

            // Act
            bool result = await session.AddPlayerAsync(client);

            // Assert
            Assert.False(result);
            Assert.DoesNotContain(client, session.Players);
        }


        [Fact]
        public async Task RemovePlayerAsync_RemovesPlayerFromSession()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var clientId = Guid.NewGuid();
            var client = new ConnectedClient(
                clientId,
                session.Id,
                "Gary",
                PlayerRole.PLAYER,
                new FakeWebSocket()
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
            var client1 = new ConnectedClient(Guid.NewGuid(), session.Id, "Ash", PlayerRole.PLAYER, new FakeWebSocket());
            var client2 = new ConnectedClient(Guid.NewGuid(), session.Id, "ASH", PlayerRole.PLAYER, new FakeWebSocket());

            await session.AddPlayerAsync(client1);

            // Act
            var result = await session.AddPlayerAsync(client2);

            // Assert
            Assert.False(result);
            Assert.Single(session.Players);
        }

        private BoardConfig CreateTwoPlayerBoard()
        {
            return new BoardConfig
            {
                Tiles = new List<Tile>
                {
                    new Tile { X = 0, Y = 0, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA },
                    new Tile { X = 1, Y = 1, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA }
                },
                WaterRoutes = new List<List<Coordinate>>()
            };
        }

        [Fact]
        public async Task AddPlayerAsync_BroadcastsLobbyStateToAllClients()
        {
            // Arrange
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, CreateTwoPlayerBoard(), 10);
            var socket1 = new FakeWebSocket();
            var client1 = new ConnectedClient(Guid.NewGuid(), session.Id, "Ash", PlayerRole.PLAYER, socket1);

            var socket2 = new FakeWebSocket();
            var client2 = new ConnectedClient(Guid.NewGuid(), session.Id, "Misty", PlayerRole.PLAYER, socket2);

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
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, CreateTwoPlayerBoard(), 10);
            var socket1 = new FakeWebSocket();
            var client1 = new ConnectedClient(Guid.NewGuid(), session.Id, "Ash", PlayerRole.PLAYER, socket1);

            var socket2 = new FakeWebSocket();
            var client2Id = Guid.NewGuid();
            var client2 = new ConnectedClient(client2Id, session.Id, "Misty", PlayerRole.PLAYER, socket2);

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
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var socket1 = new FakeWebSocket();
            var client1 = new ConnectedClient(Guid.NewGuid(), session.Id, "Ash", PlayerRole.PLAYER, socket1);
            await session.AddPlayerAsync(client1);

            var newSocket1 = new FakeWebSocket();
            var reconnectedClient = new ConnectedClient(client1.PlayerId, session.Id, "Ash", PlayerRole.PLAYER, newSocket1);

            // Act
            await session.ReconnectPlayerAsync(reconnectedClient);

            // Assert
            Assert.Single(newSocket1.SentMessages);
            Assert.Contains("PLAYER_INFO", newSocket1.SentMessages.First());
        }
    }
}
