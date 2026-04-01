using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PomomonServer.Models;
using Xunit;

namespace PomomonServer.Tests.Network
{
    public class HandshakeIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public HandshakeIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
            });
        }

        [Fact]
        public async Task Client_Can_Connect_And_Receive_HelloClient()
        {
            // Arrange
            var client = _factory.Server.CreateWebSocketClient();
            var uri = new Uri(_factory.Server.BaseAddress, "/");

            using var webSocket = await client.ConnectAsync(uri, CancellationToken.None);
            Assert.Equal(WebSocketState.Open, webSocket.State);

            // Act: Send HELLO_SERVER
            var helloServerMsg = new HelloServerData().UncheckedToMessage();
            var json = helloServerMsg.ToJson();
            var buffer = Encoding.UTF8.GetBytes(json);

            await webSocket.SendAsync(
                new ArraySegment<byte>(buffer),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );

            // Assert: Expect HELLO_CLIENT as response
            var receiveBuffer = new byte[1024 * 4];
            var result = await webSocket.ReceiveAsync(
                new ArraySegment<byte>(receiveBuffer),
                CancellationToken.None
            );

            var responseJson = Encoding.UTF8.GetString(receiveBuffer, 0, result.Count);

            // Check, wether the response is correct
            var (type, payload) = responseJson.UncheckedParseMessage();
            Assert.Equal(MessageType.HELLO_CLIENT, type);
            var helloData = Assert.IsType<HelloClientData>(payload);

            Assert.NotNull(helloData);
            Assert.NotNull(helloData.Sessions);
        }
    }
}
