using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using PomomonAI.Configuration;
using PomomonAI.Network;
using PomomonAI.State;
using PomomonAI.Tools;
using PomomonShared.Models;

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
    /// Starts a dummy HTTP server, initializes a SessionManager, and establishes a WebSocket connection.
    /// The caller can use 'await using' to automatically clean up resources.
    /// </summary>
    public static async Task<TestSessionEnvironment> SetupSessionManagerAsync(AIConfig? config = null)
    {
        var (httpUrl, wsUrl) = GetUrls();
        var listener = new HttpListener();
        listener.Prefixes.Add(httpUrl);
        listener.Start();

        if (config != null)
        {
            config.ServerUrl = wsUrl;
        }
        else
        {
            config = new AIConfig { ServerUrl = wsUrl, Name = "TestAI" };
        }
        var networkService = new ServerConnectionService(config);
        var sessionManager = new PomomonAI.Core.SessionManager(
            config,
            networkService,
            new GameStatisticsTracker(new AIConfig())
        );

        var cts = new CancellationTokenSource();
        var runTask = sessionManager.RunAsync(cts.Token);

        var context = await listener.GetContextAsync();
        var wsContext = await context.AcceptWebSocketAsync(null);
        var serverWs = wsContext.WebSocket;

        var env = new TestSessionEnvironment(listener, sessionManager, serverWs, cts, runTask);

        sessionManager.ExitHandler = (code) =>
        {
            env.HasExited = true;
            env.ExitCode = code;
            cts.Cancel();
        };

        return env;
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

    /// <summary>
    /// Creates a new SimGameState based on the arguments.
    /// </summary>
    public static SimGameState CreateState(
        short aiPlayerId,
        int aiBerries,
        (short playerId, int berries, int pomCount)[] enemies,
        (short ownerId, int count)[] pomsByOwner,
        (short ownerId, TileType type)[]? territories = null
    )
    {
        var enemiesArr = new SimPlayer[Math.Max(enemies.Length, 1)];
        var pomsArr = new SimPom[16];

        int terrCount = territories?.Length ?? 0;
        var territoriesArr = new SimTerritory[Math.Max(terrCount, 1)];

        var state = new SimGameState(enemiesArr, pomsArr, territoriesArr);

        if (terrCount > 0)
        {
            SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
            var arenaIndices = new List<int>();
            for (int i = 0; i < terrCount; i++)
            {
                territoriesArr[i] = new SimTerritory
                {
                    OwnerId = territories![i].ownerId,
                    X = i,
                    Y = 0,
                    TileType = territories[i].type,
                };
                SimGameState.TileTypeMap[(i, 0)] = territories[i].type;
                if (territories[i].type == TileType.ARENA)
                    arenaIndices.Add(i);
            }
            state.TerritoryCount = terrCount;
            SimGameState.TotalArenas = arenaIndices.Count;
            SimGameState.ArenaIndices = arenaIndices.ToArray();
        }
        else
        {
            SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();
            SimGameState.TotalArenas = 0;
            SimGameState.ArenaIndices = Array.Empty<int>();
        }

        state.Player = new SimPlayer
        {
            PlayerId = aiPlayerId,
            OwnedBerries = aiBerries,
        };

        for (int e = 0; e < enemies.Length; e++)
        {
            state.AddEnemy(
                new SimPlayer { PlayerId = enemies[e].playerId, OwnedBerries = enemies[e].berries }
            );
        }

        foreach (var (ownerId, count) in pomsByOwner)
        {
            for (int i = 0; i < count; i++)
                state.AddPom(
                    new SimPom { OwnerId = ownerId, PomId = (short)Random.Shared.Next(0, 4000) }
                );
        }

        return state;
    }

    /// <summary>
    /// Creates a generic empty SimGameState for testing.
    /// </summary>
    public static SimGameState CreateEmptyState(PhaseType phase, int maxEnemies = 2, int maxPoms = 10, int maxTerritories = 5)
    {
        var state = new SimGameState(new SimPlayer[maxEnemies], new SimPom[maxPoms], new SimTerritory[maxTerritories]);
        state.CurrentPhase = phase;
        SimGameState.TileTypeMap.Clear();
        SimGameState.TerrainTypeMap.Clear();
        SimGameState.NeighborMap.Clear();
        SimGameState.TerritoryIndexMap.Clear();
        SimGameState.TotalArenas = 0;
        SimGameState.ArenaIndices = Array.Empty<int>();
        return state;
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

public class TestSessionEnvironment : IAsyncDisposable
{
    public HttpListener Listener { get; }
    public PomomonAI.Core.SessionManager SessionManager { get; }
    public bool HasExited { get; set; }
    public int ExitCode { get; set; }
    public WebSocket ServerSocket { get; }
    public CancellationTokenSource Cts { get; }
    public Task RunTask { get; }

    public TestSessionEnvironment(
        HttpListener listener,
        PomomonAI.Core.SessionManager sessionManager,
        WebSocket serverSocket,
        CancellationTokenSource cts,
        Task runTask
    )
    {
        Listener = listener;
        SessionManager = sessionManager;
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
