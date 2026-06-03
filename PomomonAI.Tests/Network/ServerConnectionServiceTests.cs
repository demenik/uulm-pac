using System.Net.WebSockets;
using System.Text;
using PomomonAI.Configuration;
using PomomonAI.Network;
using PomomonShared.Models;

namespace PomomonAI.Tests.Network;

[Collection("NetworkTests")]
public class ServerConnectionServiceTests
{
    public ServerConnectionServiceTests()
    {
        MessageExtensions.Role = NetworkRole.Client;
    }

    [Theory]
    [InlineData("{\"messageType\":\"ERROR\",\"data\":{\"reason\":\"test\",\"code\":\"INVALID_ENUM\"}}", "Received message of type: ERROR")]
    [InlineData("{\"messageType\":\"INVALID_JSON\",", "Failed to parse message")]
    [InlineData("{\"messageType\":\"UNKNOWN_TYPE\",\"data\":{}}", "Failed to parse message")]
    [InlineData("{\"messageType\":\"ERROR\",\"data\":{}}", "Failed to parse message")] // Missing required properties
    public async Task RunAsync_ParsesMessages_CorrectlyLogs(string jsonPayload, string expectedLogSnippet)
    {
        await using var env = await Helpers.SetupConnectedServiceAsync();

        var sw = new StringWriter();
        var originalOut = Console.Out;
        var originalError = Console.Error;
        Console.SetOut(sw);
        Console.SetError(sw);

        try
        {
            var bytes = Encoding.UTF8.GetBytes(jsonPayload);
            await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

            await Helpers.WaitForConditionAsync(() => sw.ToString().Contains(expectedLogSnippet));

            env.Cts.Cancel();
            try { await env.RunTask; } catch (TaskCanceledException) { }

            var output = sw.ToString();
            Assert.Contains(expectedLogSnippet, output);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    [Fact]
    public async Task SendMessageAsync_WhenNotOpen_LogsError()
    {
        var (httpUrl, wsUrl) = Helpers.GetUrls();
        var config = new AIConfig { ServerUrl = wsUrl, Name = "TestAI" };
        var service = new ServerConnectionService(config);

        var sw = new StringWriter();
        var originalOut = Console.Out;
        Console.SetOut(sw);

        try
        {
            var payload = new ReadyData { Ready = true };
            await service.SendMessageAsync(payload);

            var output = sw.ToString();
            Assert.Contains("Cannot send message: WebSocket is not open", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task SendMessageAsync_WhenOpen_SendsData()
    {
        await using var env = await Helpers.SetupConnectedServiceAsync();

        var payload = new ReadyData { Ready = true };

        var sw = new StringWriter();
        var originalOut = Console.Out;
        Console.SetOut(sw);

        try
        {
            await Helpers.WaitForConditionAsync(() => sw.ToString().Contains("Successfully connected to the server!"));

            await env.Service.SendMessageAsync(payload);

            var buffer = new byte[8192];
            var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
            var receivedJson = Encoding.UTF8.GetString(buffer, 0, result.Count);

            Assert.Contains("\"messageType\":\"READY\"", receivedJson);
            Assert.Contains("\"ready\":true", receivedJson);

            var output = sw.ToString();
            Assert.Contains("Sent message of type: READY", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task RunAsync_ConnectionError_LogsError()
    {
        var (httpUrl, wsUrl) = Helpers.GetUrls();
        // Use an invalid port to simulate a connection error (assuming it's not open)
        var config = new AIConfig { ServerUrl = wsUrl, Name = "TestAI" };
        var service = new ServerConnectionService(config);

        var sw = new StringWriter();
        var originalOut = Console.Out;
        Console.SetOut(sw);

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await service.RunAsync(() => Task.CompletedTask, (t, p) => Task.CompletedTask, cts.Token);

            var output = sw.ToString();
            Assert.Contains("Error establishing connection", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public async Task RunAsync_ServerClosesConnection_LogsInfo()
    {
        await using var env = await Helpers.SetupConnectedServiceAsync();

        var sw = new StringWriter();
        var originalOut = Console.Out;
        Console.SetOut(sw);

        try
        {
            await env.ServerSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
            await env.RunTask;

            var output = sw.ToString();
            Assert.Contains("Server closed the connection", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
