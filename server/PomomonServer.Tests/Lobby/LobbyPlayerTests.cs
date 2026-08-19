using PomomonServer.Lobby;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Lobby
{
    public class LobbyPlayerTests
    {
        [Fact]
        public void Constructor_InitializesCorrectly()
        {
            // Arrange
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: Guid.NewGuid(),
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket
            );

            // Act
            var lobbyPlayer = new LobbyPlayer(client);

            // Assert
            Assert.Equal(client, lobbyPlayer.Client);
            Assert.Equal(CharacterType.NONE, lobbyPlayer.Client.SelectedCharacter);
            Assert.False(lobbyPlayer.IsReady);
        }

        [Fact]
        public void ReconnectClient_UpdatesClient()
        {
            // Arrange
            var socket1 = new FakeWebSocket();
            var client1 = Helpers.CreateTestConnectedClient(
                playerId: Guid.NewGuid(),
                sessionId: Guid.NewGuid(),
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket1
            );
            var lobbyPlayer = new LobbyPlayer(client1);

            var socket2 = new FakeWebSocket();
            var client2 = Helpers.CreateTestConnectedClient(
                playerId: client1.PlayerId,
                sessionId: client1.SessionId,
                name: "Ash",
                role: PlayerRole.PLAYER,
                socket: socket2
            );

            // Act
            lobbyPlayer.ReconnectClient(client2);

            // Assert
            Assert.Equal(client2, lobbyPlayer.Client);
            Assert.NotEqual(client1, lobbyPlayer.Client);
        }
    }
}
