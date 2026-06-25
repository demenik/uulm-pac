using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonAI.Configuration;
using PomomonAI.Core;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Tests.Core;

[Collection("NetworkTests")]
public class SessionManagerTests
{
    public SessionManagerTests()
    {
        MessageExtensions.Role = NetworkRole.Client;
    }

    [Fact]
    public async Task SessionManager_OnConnect_SendsHelloServer()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();

        var buffer = new byte[8192];
        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains("\"messageType\":\"HELLO_SERVER\"", json);
        Assert.Equal(ClientStatus.FetchingLobbies, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_ExplicitSessionId_NotFound_ThrowsFatalException()
    {
        var explicitSessionId = Guid.NewGuid();
        var config = new AIConfig { ServerUrl = "ws://dummy", Name = "TestAI", SessionId = explicitSessionId };

        await using var env = await Helpers.SetupSessionManagerAsync(config);

        // Receive the HELLO_SERVER message to proceed state
        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // Send a HELLO_CLIENT with empty sessions
        var helloClient = new HelloClientData { Sessions = new List<SessionInfo>() };
        var json = JsonSerializer.Serialize(helloClient.UncheckedToMessage());
        var bytes = Encoding.UTF8.GetBytes(json);

        // Act & Assert
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.HasExited);

        Assert.True(env.HasExited);
        Assert.Equal(1, env.ExitCode);
        Assert.Equal(ClientStatus.Error, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_ExplicitSessionId_Found_Connects()
    {
        var explicitSessionId = Guid.NewGuid();
        var config = new AIConfig { ServerUrl = "ws://dummy", Name = "TestAI", SessionId = explicitSessionId };

        await using var env = await Helpers.SetupSessionManagerAsync(config);

        // Wait for HELLO_SERVER
        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // Send HELLO_CLIENT containing the session
        var helloClient = new HelloClientData
        {
            Sessions = new List<SessionInfo>
            {
                new SessionInfo
                {
                    SessionId = explicitSessionId,
                    ConnectedPlayers = 1,
                    MaxPlayers = 2,
                    GameRunning = false,
                    GameConfig = null!,
                    BoardConfig = null!,
                },
            },
        };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Verify that CONNECT is sent with the target session
        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        var connectJson = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains("\"messageType\":\"CONNECT\"", connectJson);
        Assert.Contains(explicitSessionId.ToString(), connectJson);
        Assert.Equal(ClientStatus.JoiningLobby, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_Algorithm_NoAvailableLobbies_DisconnectsAndRetries()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();

        // Wait for HELLO_SERVER
        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // Send HELLO_CLIENT with only FULL or RUNNING sessions
        var helloClient = new HelloClientData
        {
            Sessions = new List<SessionInfo>
            {
                new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 2, MaxPlayers = 2, GameRunning = false, GameConfig = null!, BoardConfig = null! },
                new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 2, GameRunning = true, GameConfig = null!, BoardConfig = null! }
            }
        };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Since it retries, the server socket will get a normal closure from the client
        var closeResult = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        Assert.Equal(WebSocketMessageType.Close, closeResult.MessageType);
        Assert.Equal(ClientStatus.Disconnected, env.SessionManager.State.Status);
    }

    [Theory]
    [InlineData(1, 0, 0)] // Selects the one with 1 player over 0 players
    [InlineData(0, 0, 0)] // Selects the first one if all are 0
    [InlineData(2, 1, 1)] // Selects the one with 1 player over 2 players
    public async Task SessionManager_Algorithm_SelectsBestLobby(int playersInLobbyA, int playersInLobbyB, int expectedWinnerIndex)
    {
        await using var env = await Helpers.SetupSessionManagerAsync();

        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        var sessions = new List<SessionInfo>
        {
            new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = playersInLobbyA, MaxPlayers = 4, GameRunning = false, GameConfig = null!, BoardConfig = null! },
            new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = playersInLobbyB, MaxPlayers = 4, GameRunning = false, GameConfig = null!, BoardConfig = null! }
        };

        var expectedWinnerId = sessions[expectedWinnerIndex].SessionId;

        var helloClient = new HelloClientData { Sessions = sessions };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        var connectJson = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains(expectedWinnerId.ToString(), connectJson);
        Assert.Equal(ClientStatus.JoiningLobby, env.SessionManager.State.Status);
    }

    [Theory]
    [InlineData(ErrorCode.SESSION_DOESNT_EXIST)]
    [InlineData(ErrorCode.GAME_ALREADY_RUNNING)]
    [InlineData(ErrorCode.MAX_PLAYER_COUNT_REACHED)]
    [InlineData(ErrorCode.KICKED)]
    public async Task SessionManager_LobbyJoinError_AlgorithmMode_Retries(ErrorCode errorCode)
    {
        await using var env = await Helpers.SetupSessionManagerAsync();

        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // Send an ERROR message corresponding to a lobby join failure
        var errorData = new ErrorData { Code = errorCode, Reason = "Test" };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(errorData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        var closeResult = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        Assert.Equal(WebSocketMessageType.Close, closeResult.MessageType);
        Assert.Equal(ClientStatus.Disconnected, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_SuccessfulJoin_SetsInLobbyState()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();

        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        var sessions = new List<SessionInfo> { new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 4, GameRunning = false, GameConfig = null!, BoardConfig = null! } };
        var helloClient = new HelloClientData { Sessions = sessions };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None); // receive CONNECT

        // Server acknowledges connect
        var connectedData = new ConnectedData { PlayerId = Guid.NewGuid(), ReconnectToken = Guid.NewGuid() };
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(connectedData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // State should transition to InLobby
        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.Status == ClientStatus.InLobby);
        Assert.Equal(ClientStatus.InLobby, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_ReceivesGameStart_TransitionsToInGame()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();

        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        var sessions = new List<SessionInfo> { new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 4, GameRunning = false, GameConfig = null!, BoardConfig = null! } };
        var helloClient = new HelloClientData { Sessions = sessions };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None); // CONNECT

        var connectedData = new ConnectedData { PlayerId = Guid.NewGuid(), ReconnectToken = Guid.NewGuid() };
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(connectedData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.Status == ClientStatus.InLobby);

        var gameStartData = new GameStartData();
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gameStartData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.Status == ClientStatus.InGame);
        Assert.Equal(ClientStatus.InGame, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_InGame_ReceivesSupplyUpdate_UpdatesAiPlayerState()
    {
        // Arrange
        await using var env = await Helpers.SetupSessionManagerAsync();
        var myPlayerId = Guid.NewGuid();

        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        var sessions = new List<SessionInfo> { new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 4, GameRunning = false, GameConfig = null!, BoardConfig = null! } };
        var helloClient = new HelloClientData { Sessions = sessions };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None); // CONNECT

        var connectedData = new ConnectedData { PlayerId = myPlayerId, ReconnectToken = Guid.NewGuid() };
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(connectedData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.Status == ClientStatus.InLobby);

        var gameStartData = new GameStartData();
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gameStartData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.Status == ClientStatus.InGame);

        // Act
        var supplyUpdate = new SupplyUpdateData
        {
            Poms = new List<Pom>(),
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = myPlayerId, Spent = 1, Gained = 4, Total = 25 }
            }
        };
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(supplyUpdate.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Assert
        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.PlayerId.HasValue);
        Assert.True(env.SessionManager.State.PlayerId.HasValue);
    }

    [Theory]
    [InlineData(true)]  // Game started, should end up InGame
    [InlineData(false)] // Game not started, should end up InLobby
    public async Task SessionManager_Reconnect_SuccessFlow(bool gameStarted)
    {
        var (httpUrl, wsUrl) = Helpers.GetUrls();
        var listener = new System.Net.HttpListener();
        listener.Prefixes.Add(httpUrl);
        listener.Start();

        var config = new AIConfig { ServerUrl = wsUrl, Name = "TestAI" };
        var networkService = new PomomonAI.Network.ServerConnectionService(config);
        var sessionManager = new PomomonAI.Core.SessionManager(
            config,
            networkService,
            new GameStatisticsTracker(new AIConfig())
        );

        // Simulate existing reconnect data
        sessionManager.State.ReconnectToken = Guid.NewGuid();
        sessionManager.State.PlayerId = Guid.NewGuid();
        sessionManager.State.SessionId = Guid.NewGuid();

        var cts = new CancellationTokenSource();
        var runTask = sessionManager.RunAsync(cts.Token);

        var context = await listener.GetContextAsync();
        var wsContext = await context.AcceptWebSocketAsync(null);
        var serverWs = wsContext.WebSocket;

        var buffer = new byte[8192];
        var result = await serverWs.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

        // Verify client sent RECONNECT and is in Reconnecting state
        Assert.Contains("\"messageType\":\"RECONNECT\"", json);
        Assert.Equal(ClientStatus.Reconnecting, sessionManager.State.Status);

        // Server acknowledges reconnect with CONNECTED
        var connectedData = new ConnectedData { PlayerId = sessionManager.State.PlayerId.Value, ReconnectToken = sessionManager.State.ReconnectToken.Value };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(connectedData.UncheckedToMessage()));
        await serverWs.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        if (gameStarted)
        {
            var gameState = new GameStateData { Players = new(), Poms = new(), Territory = new() };
            bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gameState.UncheckedToMessage()));
            await serverWs.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

            await Helpers.WaitForConditionAsync(() => sessionManager.State.Status == ClientStatus.InGame);
            Assert.Equal(ClientStatus.InGame, sessionManager.State.Status);
        }
        else
        {
            await Helpers.WaitForConditionAsync(() => sessionManager.State.Status == ClientStatus.InLobby);
            Assert.Equal(ClientStatus.InLobby, sessionManager.State.Status);
        }

        cts.Cancel();
        try { await runTask; } catch { }
        if (serverWs.State == WebSocketState.Open) { serverWs.Abort(); }
        listener.Stop();
    }

    [Theory]
    [InlineData(ErrorCode.RECONNECT_TOKEN_DOESNT_EXIST)]
    [InlineData(ErrorCode.PLAYER_DOESNT_EXIST)]
    [InlineData(ErrorCode.SESSION_DOESNT_EXIST)]
    [InlineData(ErrorCode.KICKED)]
    public async Task SessionManager_Reconnect_ErrorFlow_FallsBackToCleanJoin(ErrorCode errorCode)
    {
        var (httpUrl, wsUrl) = Helpers.GetUrls();
        var listener = new System.Net.HttpListener();
        listener.Prefixes.Add(httpUrl);
        listener.Start();

        var config = new AIConfig { ServerUrl = wsUrl, Name = "TestAI" };
        var networkService = new PomomonAI.Network.ServerConnectionService(config);
        var sessionManager = new PomomonAI.Core.SessionManager(
            config,
            networkService,
            new GameStatisticsTracker(new AIConfig())
        );

        sessionManager.State.ReconnectToken = Guid.NewGuid();
        sessionManager.State.PlayerId = Guid.NewGuid();
        sessionManager.State.SessionId = Guid.NewGuid();

        var cts = new CancellationTokenSource();
        var runTask = sessionManager.RunAsync(cts.Token);

        var context = await listener.GetContextAsync();
        var wsContext = await context.AcceptWebSocketAsync(null);
        var serverWs = wsContext.WebSocket;

        var buffer = new byte[8192];
        await serverWs.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None); // receive RECONNECT

        Assert.Equal(ClientStatus.Reconnecting, sessionManager.State.Status);

        // Server sends error rejecting reconnect
        var errorData = new ErrorData { Code = errorCode, Reason = "Rejected" };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(errorData.UncheckedToMessage()));
        await serverWs.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Verify the client deletes the tokens and forces a retry (disconnects the websocket)
        var closeResult = await serverWs.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        Assert.Null(sessionManager.State.ReconnectToken);
        Assert.Null(sessionManager.State.PlayerId);
        Assert.Null(sessionManager.State.SessionId);
        Assert.Equal(ClientStatus.Disconnected, sessionManager.State.Status);
        Assert.Equal(WebSocketMessageType.Close, closeResult.MessageType);

        cts.Cancel();
        try { await runTask; } catch { }
        if (serverWs.State == WebSocketState.Open) { serverWs.Abort(); }
        listener.Stop();
    }

    [Fact]
    public async Task SessionManager_Victory_Algorithm_SendsLeaveSession()
    {
        var config = new AIConfig { ServerUrl = "ws://dummy", Name = "TestAI" };
        await using var env = await Helpers.SetupSessionManagerAsync(config);

        // Receive HELLO_SERVER
        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        env.SessionManager.State.Status = ClientStatus.InGame;

        var victoryData = new VictoryData
        {
            PomomonArenaChampion = Guid.NewGuid(),
            WinReason = WinReason.ONLY_PLAYER_WITH_POMS,
            PlayerStats = new(),
            RoundStats = new()
        };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(victoryData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains("\"messageType\":\"LEAVE_SESSION\"", json);
        Assert.Equal(ClientStatus.FetchingLobbies, env.SessionManager.State.Status);
    }

    [Fact]
    public async Task SessionManager_Victory_ExplicitSessionId_Exits()
    {
        var explicitSessionId = Guid.NewGuid();
        var config = new AIConfig { ServerUrl = "ws://dummy", Name = "TestAI", SessionId = explicitSessionId };
        await using var env = await Helpers.SetupSessionManagerAsync(config);

        // Receive HELLO_SERVER
        var buffer = new byte[8192];
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        env.SessionManager.State.Status = ClientStatus.InGame;

        var victoryData = new VictoryData
        {
            PomomonArenaChampion = Guid.NewGuid(),
            WinReason = WinReason.ONLY_PLAYER_WITH_POMS,
            PlayerStats = new(),
            RoundStats = new()
        };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(victoryData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.HasExited);

        Assert.True(env.HasExited);
        Assert.Equal(0, env.ExitCode);
    }
}
