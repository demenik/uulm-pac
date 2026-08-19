using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PomomonShared.Models;
using PomomonServer.Network;
using PomomonServer.Services;

namespace PomomonServer.Tests.Network
{
    public class ChatIntegrationTests
    {
        private readonly Mock<ILogger<ChatService>> _chatLoggerMock;
        private readonly IConfiguration _configuration;

        public ChatIntegrationTests()
        {
            _chatLoggerMock = new Mock<ILogger<ChatService>>();

            var inMemorySettings = new Dictionary<string, string?>
            {
                { "CHAT_URL", "http://api.example.com" },
                { "BOT_TOKEN", "test-token" },
            };

            _configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();
        }

        [Fact]
        public async Task SessionManager_Initialization_CreatesInitialChatroom()
        {
            // Arrange
            var chatCreated = false;
            var chatRoomId = Guid.NewGuid();
            var expectedResponse = new CreateChatroomResponse
            {
                Id = chatRoomId,
                Name = "Lobby: Test",
                Image = "img",
                Unlisted = true,
                Pinned = false,
                Deleted = false,
                IsTownsquare = false,
                BotsAllowed = true,
                CreatedAt = DateTime.UtcNow.ToString("O"),
            };

            var handler = new MockHttpMessageHandler(async request =>
            {
                if (
                    request.Method == HttpMethod.Post
                    && request.RequestUri!.PathAndQuery.Contains("chatrooms")
                )
                {
                    chatCreated = true;
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(expectedResponse),
                    };
                }
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            });

            var httpClient = new HttpClient(handler);
            var chatService = new ChatService(httpClient, _configuration, _chatLoggerMock.Object);

            var configService = new ConfigService();
            configService.LoadConfigPairFromJson(
                "test",
                BoardConfig.Default.ToJson(),
                MatchConfig.Default.ToJson()
            );

            // Act
            // The constructor calls EnsureOpenLobbyExistsAsync which calls CreateSessionAsync
            var manager = new SessionManager(configService, chatService, _configuration);

            // Wait for background task
            await Task.Delay(200);

            // Assert
            Assert.True(chatCreated, "Chatroom should have been created during initialization.");

            // Use reflection to verify the session has the ChatRoomId
            var sessionsField = typeof(SessionManager).GetField(
                "_sessions",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            var sessions =
                (System.Collections.Concurrent.ConcurrentDictionary<Guid, Session>)
                    sessionsField!.GetValue(manager)!;

            var session = sessions.Values.First();
            Assert.Equal(chatRoomId, session.ChatRoomId);
        }

        [Fact]
        public async Task LobbyClass_BroadcastsChatInfo_WhenPlayerJoins()
        {
            // Arrange
            var sessionId = Guid.NewGuid();
            var chatRoomId = Guid.NewGuid();
            var chatUrl = "http://api.example.com";

            var boardConfig = BoardConfig.Default;
            var matchConfig = MatchConfig.Default;

            var session = new Session(sessionId, matchConfig, boardConfig, 5);
            session.ChatRoomId = chatRoomId;
            session.ChatUrl = chatUrl;

            var socket = new FakeWebSocket();
            var manager = Helpers.CreateTestSessionManager();
            var client = new ConnectedClient(
                Guid.NewGuid(),
                sessionId,
                "Test",
                PlayerRole.PLAYER,
                socket,
                manager
            );

            // Act
            await session.AddPlayerAsync(client);

            // Assert
            var lastMessage = socket.SentMessages.LastOrDefault();
            Assert.NotNull(lastMessage);

            var (type, payload) = lastMessage.UncheckedParseMessage();
            Assert.Equal(MessageType.PLAYER_INFO, type);

            var playerInfo = (PlayerInfoData)payload;
            Assert.Equal(chatRoomId, playerInfo.RoomId);
            Assert.Equal(chatUrl, playerInfo.ChatUrl);
        }

        [Fact]
        public async Task SessionManager_CleanupEmptyLobbies_DeletesChatroom()
        {
            // Arrange
            var chatDeleted = false;
            var chatRoomId = Guid.NewGuid();

            var handler = new MockHttpMessageHandler(async request =>
            {
                if (request.Method == HttpMethod.Post)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(
                            new CreateChatroomResponse
                            {
                                Id = chatRoomId,
                                Name = "Lobby",
                                Image = "img",
                                Unlisted = true,
                                Pinned = false,
                                Deleted = false,
                                IsTownsquare = false,
                                BotsAllowed = true,
                                CreatedAt = DateTime.UtcNow.ToString("O"),
                            }
                        ),
                    };
                }
                if (
                    request.Method == HttpMethod.Delete
                    && request.RequestUri!.PathAndQuery.Contains($"/chatrooms/{chatRoomId}")
                )
                {
                    chatDeleted = true;
                    return new HttpResponseMessage(HttpStatusCode.OK);
                }
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            var httpClient = new HttpClient(handler);
            var chatService = new ChatService(httpClient, _configuration, _chatLoggerMock.Object);
            var configService = new ConfigService();
            configService.LoadConfigPairFromJson(
                "test",
                BoardConfig.Default.ToJson(),
                MatchConfig.Default.ToJson()
            );

            var manager = new SessionManager(configService, chatService, _configuration);
            await Task.Delay(200); // Wait for initial lobby creation

            var initialSessions = await manager.GetAvailableSessionsAsync();
            var sessionId = initialSessions[0].SessionId;

            // Fill up session A to force creation of session B
            var clients = new List<ConnectedClient>();
            for (int i = 0; i < initialSessions[0].MaxPlayers; i++)
            {
                var client = new ConnectedClient(
                    Guid.NewGuid(),
                    sessionId,
                    $"P{i}",
                    PlayerRole.PLAYER,
                    new FakeWebSocket(),
                    manager
                );
                await manager.TryJoinSessionAsync(client, Guid.NewGuid());
                clients.Add(client);
            }

            // This should trigger creation of a second lobby (and chatroom)
            await manager.GetAvailableSessionsAsync();
            await Task.Delay(200);

            // Act: Empty the first session
            foreach (var client in clients)
            {
                await manager.LeaveSessionAsync(client.PlayerId);
            }

            // Assert
            // The first session was empty, and there was another open lobby.
            // CleanupEmptyLobbiesAsync should have removed it and triggered chat deletion.
            Assert.True(chatDeleted, "Chatroom should have been deleted for empty lobby.");
        }
    }

    public class MockHttpMessageHandler : DelegatingHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public MockHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            return await _handler(request);
        }
    }
}
