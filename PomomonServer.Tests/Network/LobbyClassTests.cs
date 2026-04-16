using PomomonServer.Lobby;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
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
                playerId: Guid.NewGuid(),
                sessionId: session.Id,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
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
                playerId: Guid.NewGuid(),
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
            var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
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
    }
}
