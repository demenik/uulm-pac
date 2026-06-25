using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using PomomonAI.Core;
using PomomonShared.Models;

namespace PomomonAI.Tests.Core;

[Collection("NetworkTests")]
public class LobbyManagerTests
{
    public LobbyManagerTests()
    {
        MessageExtensions.Role = NetworkRole.Client;
    }

    private async Task AdvanceToInLobbyState(TestSessionEnvironment env, Guid expectedPlayerId)
    {
        var buffer = new byte[8192];

        // Wait for HELLO_SERVER
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // Send HELLO_CLIENT
        var sessions = new List<SessionInfo> { new SessionInfo { SessionId = Guid.NewGuid(), ConnectedPlayers = 1, MaxPlayers = 4, GameRunning = false, GameConfig = null!, BoardConfig = null! } };
        var helloClient = new HelloClientData { Sessions = sessions };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(helloClient.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Wait for CONNECT
        await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // Send CONNECTED
        var connectedData = new ConnectedData { PlayerId = expectedPlayerId, ReconnectToken = Guid.NewGuid() };
        bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(connectedData.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        await Helpers.WaitForConditionAsync(() => env.SessionManager.State.Status == ClientStatus.InLobby);
    }

    [Fact]
    public async Task LobbyManager_AIHasNoCharacter_SelectsAvailableCharacter()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();
        var myPlayerId = Guid.NewGuid();
        await AdvanceToInLobbyState(env, myPlayerId);

        // Send PLAYER_INFO where AI has no character and one human has LUKAS
        var playerInfo = new PlayerInfoData
        {
            SessionId = Guid.NewGuid(),
            RoomId = Guid.NewGuid(),
            ChatUrl = "ws://chat",
            MaxPlayers = 4,
            TimerStart = 0,
            GameRunning = false,
            Spectators = new List<string>(),
            Players = new List<PlayerEntry>
            {
                new PlayerEntry { PlayerId = Guid.NewGuid(), Name = "Human", Role = PlayerRole.PLAYER, Character = CharacterType.LUKAS, Ready = false },
                new PlayerEntry { PlayerId = myPlayerId, Name = "TestAI", Role = PlayerRole.AI, Character = CharacterType.NONE, Ready = false }
            }
        };

        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(playerInfo.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Verify CHARACTER_CHOSEN is sent
        var buffer = new byte[8192];
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains("\"messageType\":\"CHARACTER_CHOSEN\"", json);
        Assert.DoesNotContain("\"character\":\"NONE\"", json);
        Assert.DoesNotContain("\"character\":\"LUKAS\"", json);
    }

    [Fact]
    public async Task LobbyManager_AIAlreadyHasCharacterButNotReady_SendsReady()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();
        var myPlayerId = Guid.NewGuid();
        await AdvanceToInLobbyState(env, myPlayerId);

        var playerInfo = new PlayerInfoData
        {
            SessionId = Guid.NewGuid(),
            RoomId = Guid.NewGuid(),
            ChatUrl = "ws://chat",
            MaxPlayers = 4,
            TimerStart = 0,
            GameRunning = false,
            Spectators = new List<string>(),
            Players = new List<PlayerEntry>
            {
                new PlayerEntry { PlayerId = myPlayerId, Name = "TestAI", Role = PlayerRole.AI, Character = CharacterType.RAPHAEL, Ready = false }
            }
        };

        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(playerInfo.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        var buffer = new byte[8192];
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains("\"messageType\":\"READY\"", json);
        Assert.Contains("\"ready\":true", json);
    }

    [Fact]
    public async Task LobbyManager_AIAlreadyHasCharacterAndIsReady_DoesNotSelectOrSendReady()
    {
        await using var env = await Helpers.SetupSessionManagerAsync();
        var myPlayerId = Guid.NewGuid();
        await AdvanceToInLobbyState(env, myPlayerId);

        var playerInfo = new PlayerInfoData
        {
            SessionId = Guid.NewGuid(),
            RoomId = Guid.NewGuid(),
            ChatUrl = "ws://chat",
            MaxPlayers = 4,
            TimerStart = 0,
            GameRunning = false,
            Spectators = new List<string>(),
            Players = new List<PlayerEntry>
            {
                new PlayerEntry { PlayerId = myPlayerId, Name = "TestAI", Role = PlayerRole.AI, Character = CharacterType.RAPHAEL, Ready = true }
            }
        };

        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(playerInfo.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        // Verify NO message is sent (expect timeout)
        var buffer = new byte[8192];
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token)
        );
    }

    [Theory]
    [InlineData(CharacterType.LUKAS, CharacterType.RAPHAEL)]
    [InlineData(CharacterType.JANA, CharacterType.LARA)]
    public async Task LobbyManager_AvoidsMultipleUsedCharacters(CharacterType human1, CharacterType human2)
    {
        await using var env = await Helpers.SetupSessionManagerAsync();
        var myPlayerId = Guid.NewGuid();
        await AdvanceToInLobbyState(env, myPlayerId);

        var playerInfo = new PlayerInfoData
        {
            SessionId = Guid.NewGuid(),
            RoomId = Guid.NewGuid(),
            ChatUrl = "ws://chat",
            MaxPlayers = 4,
            TimerStart = 0,
            GameRunning = false,
            Spectators = new List<string>(),
            Players = new List<PlayerEntry>
            {
                new PlayerEntry { PlayerId = Guid.NewGuid(), Name = "H1", Role = PlayerRole.PLAYER, Character = human1, Ready = false },
                new PlayerEntry { PlayerId = Guid.NewGuid(), Name = "H2", Role = PlayerRole.PLAYER, Character = human2, Ready = false },
                new PlayerEntry { PlayerId = myPlayerId, Name = "TestAI", Role = PlayerRole.AI, Character = CharacterType.NONE, Ready = false }
            }
        };

        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(playerInfo.UncheckedToMessage()));
        await env.ServerSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

        var buffer = new byte[8192];
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var result = await env.ServerSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

        Assert.Contains("\"messageType\":\"CHARACTER_CHOSEN\"", json);
        Assert.DoesNotContain($"\"character\":\"{human1}\"", json);
        Assert.DoesNotContain($"\"character\":\"{human2}\"", json);
        Assert.DoesNotContain("\"character\":\"NONE\"", json);
    }
}
