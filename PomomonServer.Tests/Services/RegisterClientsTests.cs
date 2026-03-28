using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Moq;
using PomomonServer.Models;
using Xunit;

namespace PomomonServer.Tests;

public class RegisterClientsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RegisterClientsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    // Test that the server recognizes the role and sends a corresponding JSON broadcast message
    public async Task Client_Transmits_Role_On_Connection()
    {
        var client = _factory.Server.CreateWebSocketClient();
        var uri = new Uri(_factory.Server.BaseAddress, "/ws?role=spieler");

        using var webSocket = await client.ConnectAsync(uri, CancellationToken.None);

        var buffer = new byte[1024 * 4];
        var result = await webSocket.ReceiveAsync(
            new ArraySegment<byte>(buffer),
            CancellationToken.None
        );
        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);

        using var doc = JsonDocument.Parse(message);
        Assert.Equal("client_joined", doc.RootElement.GetProperty("event").GetString());
        Assert.Equal("Player", doc.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    // A test that verifies that exactly 4 players are accepted, the 5th player is rejected, and spectators
    // can join without restriction.
    public async Task WebSocketHandler_Limits_Players_Directly()
    {
        // Arrange
        var mockOptions = new Mock<IOptionsMonitor<BoardConfig>>();
        mockOptions.Setup(o => o.CurrentValue).Returns(new BoardConfig());

        var handler = new WebSocketHandler(mockOptions.Object);
        var mockSocket = new Mock<WebSocket>();

        // Act & Assert
        // Connect 4 players
        for (int i = 0; i < 4; i++)
        {
            var id = await handler.AddConnectionAsync(mockSocket.Object, ClientRole.Player);
            Assert.NotNull(id);
        }

        // Try 5th player
        var fifthId = await handler.AddConnectionAsync(mockSocket.Object, ClientRole.Player);
        Assert.Null(fifthId);

        // Spectator should still be able to join
        var spectatorId = await handler.AddConnectionAsync(mockSocket.Object, ClientRole.Spectator);
        Assert.NotNull(spectatorId);
    }
}
