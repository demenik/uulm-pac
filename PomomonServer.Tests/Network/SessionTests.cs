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

        [Fact]
        public async Task AddPlayerAsync_SpectatorCanJoinWhenSessionFull()
        {
            // Arrange
            var board = new BoardConfig
            {
                Tiles = new List<Tile>
                {
                    new Tile { X = 0, Y = 0, Type = TileType.STARTFIELD, Terrain = TerrainType.SAVANNA }
                },
                WaterRoutes = new List<List<Coordinate>>()
            };
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, board, 10);
            var player = new ConnectedClient(Guid.NewGuid(), session.Id, "Ash", PlayerRole.PLAYER, new FakeWebSocket());
            var spectator = new ConnectedClient(Guid.NewGuid(), session.Id, "Misty", PlayerRole.SPECTATOR, new FakeWebSocket());

            await session.AddPlayerAsync(player);

            // Act
            var result = await session.AddPlayerAsync(spectator);

            // Assert
            Assert.True(result);
            Assert.Equal(2, session.Players.Count);
        }
    }
}
