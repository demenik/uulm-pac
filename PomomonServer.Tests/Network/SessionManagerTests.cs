using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class SessionManagerTests
    {
        [Fact]
        public void Constructor_AlwaysCreatesInitialOpenLobby()
        {
            // Act
            var manager = Helpers.CreateTestSessionManager();
            var sessions = manager.GetAvailableSessions();

            // Assert
            Assert.Single(sessions);
            Assert.False(sessions[0].GameRunning);
            Assert.Equal(0, sessions[0].ConnectedPlayers);
        }

        [Fact]
        public async Task TryJoinSessionAsync_ValidClient_ReturnsTrueAndStoresToken()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var clientId = Guid.NewGuid();
            var token = Guid.NewGuid();
            var client = new ConnectedClient(
                clientId,
                sessionId,
                "Ash",
                PlayerRole.PLAYER,
                new FakeWebSocket(),
                manager
            );

            // Act
            var result = await manager.TryJoinSessionAsync(client, token);

            // Assert
            Assert.Null(result);

            var reconnectData = new ReconnectData
            {
                SessionId = sessionId,
                PlayerId = clientId,
                ReconnectToken = token,
            };
            var (info, error) = manager.ValidateReconnect(reconnectData);

            Assert.Null(error);
            Assert.NotNull(info);
            Assert.Equal("Ash", info.Name);
            Assert.Equal(PlayerRole.PLAYER, info.Role);
        }

        [Fact]
        public async Task TryJoinSessionAsync_PlayerAlreadyInSession_ReturnsFalse()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var clientId = Guid.NewGuid();
            var client = new ConnectedClient(
                clientId,
                sessionId,
                "Ash",
                PlayerRole.PLAYER,
                new FakeWebSocket(),
                manager
            );

            await manager.TryJoinSessionAsync(client, Guid.NewGuid());

            // Act: Try to join a second time
            var result = await manager.TryJoinSessionAsync(client, Guid.NewGuid());

            // Assert
            Assert.Equal(ErrorCode.ALREADY_CONNECTED, result);
        }

        [Fact]
        public async Task LeaveSessionAsync_LastRemainingLobby_IsNotDeleted()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var clientId = Guid.NewGuid();
            var client = new ConnectedClient(
                clientId,
                sessionId,
                "Ash",
                PlayerRole.PLAYER,
                new FakeWebSocket(),
                manager
            );

            await manager.TryJoinSessionAsync(client, Guid.NewGuid());

            // Act
            await manager.LeaveSessionAsync(clientId);

            // Assert: The lobby is empty but it is the only one, thus it should not be deleted
            var sessions = manager.GetAvailableSessions();
            Assert.Single(sessions);
        }

        [Fact]
        public async Task LeaveSessionAsync_EmptyLobbyWithOtherOpenLobbies_IsCleanedUp()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var initialSession = manager.GetAvailableSessions()[0];
            var clientsInSessionA = new List<ConnectedClient>();

            for (int i = 0; i < initialSession.MaxPlayers; i++)
            {
                var client = new ConnectedClient(
                    Guid.NewGuid(),
                    initialSession.SessionId,
                    $"Player{i}",
                    PlayerRole.PLAYER,
                    new FakeWebSocket(),
                    manager
                );
                var joinedResult = await manager.TryJoinSessionAsync(client, Guid.NewGuid());
                Assert.Null(joinedResult);
                clientsInSessionA.Add(client);
            }

            // GetAvailableSessions() will create a second session as the first one is full
            var sessions = manager.GetAvailableSessions();
            Assert.Equal(2, sessions.Count);

            // Act: Player 1 leaves the first session
            await manager.LeaveSessionAsync(clientsInSessionA[0].PlayerId);

            // Assert: The first one should have been deleted
            var remainingSessions = manager.GetAvailableSessions();
            Assert.Single(remainingSessions);
        }
    }
}
