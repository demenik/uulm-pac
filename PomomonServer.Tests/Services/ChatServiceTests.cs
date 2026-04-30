using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PomomonServer.Models;
using PomomonServer.Services;

namespace PomomonServer.Tests.Services
{
    public class ChatServiceTests
    {
        private readonly Mock<ILogger<ChatService>> _loggerMock;
        private readonly IConfiguration _configuration;

        public ChatServiceTests()
        {
            _loggerMock = new Mock<ILogger<ChatService>>();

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
        public async Task CreateChatroomAsync_Success_ReturnsResponse()
        {
            // Arrange
            var expectedResponse = new CreateChatroomResponse
            {
                Id = Guid.NewGuid(),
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
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(expectedResponse),
                };
            });

            var httpClient = new HttpClient(handler);
            var chatService = new ChatService(httpClient, _configuration, _loggerMock.Object);

            // Act
            var result = await chatService.CreateChatroomAsync("Test");

            // Assert
            Assert.NotNull(result);
            Assert.Equal(expectedResponse.Id, result.Id);
            Assert.Equal(expectedResponse.Name, result.Name);
        }

        [Fact]
        public async Task DeleteChatroomAsync_Success_ReturnsTrue()
        {
            // Arrange
            var handler = new MockHttpMessageHandler(async request =>
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            var httpClient = new HttpClient(handler);
            var chatService = new ChatService(httpClient, _configuration, _loggerMock.Object);

            // Act
            var result = await chatService.DeleteChatroomAsync(Guid.NewGuid());

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task RemoveMemberAsync_Success_ReturnsTrue()
        {
            // Arrange
            var handler = new MockHttpMessageHandler(async request =>
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            var httpClient = new HttpClient(handler);
            var chatService = new ChatService(httpClient, _configuration, _loggerMock.Object);

            // Act
            var result = await chatService.RemoveMemberAsync(Guid.NewGuid(), Guid.NewGuid());

            // Assert
            Assert.True(result);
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
