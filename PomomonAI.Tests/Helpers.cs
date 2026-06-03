using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using PomomonAI.Configuration;
using PomomonAI.Network;

namespace PomomonAI.Tests;

public static class Helpers
{
    /// <summary>
    /// Gets an available ephemeral port and returns corresponding HTTP and WS URLs.
    /// </summary>
    public static (string HttpUrl, string WsUrl) GetUrls()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return ($"http://localhost:{port}/", $"ws://localhost:{port}/");
    }

    /// <summary>
    /// Starts a dummy HTTP server, initializes a ServerConnectionService, and establishes a WebSocket connection.
    /// The caller can use 'await using' to automatically clean up resources.
    /// </summary>
    public static async Task<TestServerEnvironment> SetupConnectedServiceAsync()
    {
        var (httpUrl, wsUrl) = GetUrls();
        var listener = new HttpListener();
        listener.Prefixes.Add(httpUrl);
        listener.Start();

        var config = new AIConfig { ServerUrl = wsUrl, Name = "TestAI" };
        var service = new ServerConnectionService(config);

        var cts = new CancellationTokenSource();
        var runTask = service.RunAsync(() => Task.CompletedTask, (t, p) => Task.CompletedTask, cts.Token);

        var context = await listener.GetContextAsync();
        var wsContext = await context.AcceptWebSocketAsync(null);
        var serverWs = wsContext.WebSocket;

        return new TestServerEnvironment(listener, service, serverWs, cts, runTask);
    }

    /// <summary>
    /// Polls the specified condition every 10ms until it evaluates to true or the timeout is reached.
    /// Returns true if the condition was met, false if it timed out.
    /// </summary>
    public static async Task<bool> WaitForConditionAsync(Func<bool> condition, int timeoutMs = 3000)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMs));
        while (!condition() && !cts.IsCancellationRequested)
        {
            await Task.Delay(10);
        }
        return condition();
    }
}

public class TestServerEnvironment : IAsyncDisposable
{
    public HttpListener Listener { get; }
    public ServerConnectionService Service { get; }
    public WebSocket ServerSocket { get; }
    public CancellationTokenSource Cts { get; }
    public Task RunTask { get; }

    public TestServerEnvironment(
        HttpListener listener,
        ServerConnectionService service,
        WebSocket serverSocket,
        CancellationTokenSource cts,
        Task runTask
    )
    {
        Listener = listener;
        Service = service;
        ServerSocket = serverSocket;
        Cts = cts;
        RunTask = runTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (!Cts.IsCancellationRequested)
            Cts.Cancel();

        if (
            ServerSocket.State != WebSocketState.Closed
            && ServerSocket.State != WebSocketState.Aborted
        )
            ServerSocket.Abort();

        if (Listener.IsListening)
        {
            Listener.Stop();
            Listener.Close();
        }

        try
        {
            await RunTask;
        }
        catch { }
        Cts.Dispose();
    }
}
