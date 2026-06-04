using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonAI.Configuration;
using PomomonAI.Core;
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
                new SessionInfo { SessionId = explicitSessionId, ConnectedPlayers = 1, MaxPlayers = 2, GameRunning = false, GameConfig = null, BoardConfig = null }
            }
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
                new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 2, MaxPlayers = 2, GameRunning = false, GameConfig = null, BoardConfig = null },
                new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 2, GameRunning = true, GameConfig = null, BoardConfig = null }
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
            new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = playersInLobbyA, MaxPlayers = 4, GameRunning = false, GameConfig = null, BoardConfig = null },
            new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = playersInLobbyB, MaxPlayers = 4, GameRunning = false, GameConfig = null, BoardConfig = null }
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

        var sessions = new List<SessionInfo> { new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 4, GameRunning = false, GameConfig = null, BoardConfig = null } };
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

        var sessions = new List<SessionInfo> { new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 4, GameRunning = false, GameConfig = null, BoardConfig = null } };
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
}
