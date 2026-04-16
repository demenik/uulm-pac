using PomomonServer.Lobby;
using PomomonServer.Models;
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
            var client = new ConnectedClient(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Ash",
                PlayerRole.PLAYER,
                socket
            );

            // Act
            var lobbyPlayer = new LobbyPlayer(client);

            // Assert
            Assert.Equal(client, lobbyPlayer.Client);
            Assert.Equal(CharacterType.NONE, lobbyPlayer.SelectedCharacter);
            Assert.False(lobbyPlayer.IsReady);
        }

        [Fact]
        public void ReconnectClient_UpdatesClient()
        {
            // Arrange
            var socket1 = new FakeWebSocket();
            var client1 = new ConnectedClient(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Ash",
                PlayerRole.PLAYER,
                socket1
            );
            var lobbyPlayer = new LobbyPlayer(client1);

            var socket2 = new FakeWebSocket();
            var client2 = new ConnectedClient(
                client1.PlayerId,
                client1.SessionId,
                "Ash",
                PlayerRole.PLAYER,
                socket2
            );

            // Act
            lobbyPlayer.ReconnectClient(client2);

            // Assert
            Assert.Equal(client2, lobbyPlayer.Client);
            Assert.NotEqual(client1, lobbyPlayer.Client);
        }
    }
}
