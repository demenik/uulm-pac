using System.Reflection;
using System.Text.Json;
using PomomonServer.Ingame;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

public class JoinIngameTests
{
    [Fact]
    public async Task ReconnectingPlayer_ReceivesCorrectSyncData()
    {
        // Arrange
        var matchConfig = MatchConfig.Default;
        var session = new Session(Guid.NewGuid(), matchConfig, BoardConfig.Default, 10);
        var ingame = (IngameClass)typeof(Session).GetField("_ingame", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session)!;

        var player1Id = Guid.NewGuid();
        var client1 = Helpers.CreateTestConnectedClient(
            player1Id,
            session.Id,
            "P1",
            PlayerRole.PLAYER
        );
        await session.AddPlayerAsync(client1);
        await session.StartGame(); // Starts Round 1, SUPPLY_PHASE

        // Act - Reconnect
        var socketReconnect = new FakeWebSocket();
        var clientReconnect = Helpers.CreateTestConnectedClient(
            player1Id,
            session.Id,
            "P1",
            PlayerRole.PLAYER,
            socketReconnect
        );
        socketReconnect.ClearSentMessages();
        await session.ReconnectPlayerAsync(clientReconnect);

        // Assert
        var messages = socketReconnect.SentMessages;

        var gameStateMsg = messages.FirstOrDefault(m => m.Contains("GAMESTATE"));
        var phaseStartMsg = messages.FirstOrDefault(m => m.Contains("PHASE_START"));

        Assert.NotNull(gameStateMsg);
        Assert.NotNull(phaseStartMsg);

        // GameState should be before PhaseStart
        var msgList = messages.ToList();
        int gameStateIdx = msgList.IndexOf(gameStateMsg!);
        int phaseStartIdx = msgList.IndexOf(phaseStartMsg!);
        Assert.True(gameStateIdx < phaseStartIdx, "GAMESTATE should be sent before PHASE_START");

        // Verify PhaseStart content
        var phaseStart = JsonDocument.Parse(phaseStartMsg).RootElement.GetProperty("data");

        Assert.Equal("SUPPLY_PHASE", phaseStart.GetProperty("phase").GetString());
        Assert.Equal(1, phaseStart.GetProperty("round").GetInt32());

        long expectedPhaseEnd = ingame.PhaseExpectedEnd;
        long expectedActionEnd = expectedPhaseEnd - matchConfig.Durations.SupplyAnimation;

        long actualPhaseEnd = phaseStart.GetProperty("phaseEnd").GetInt64();
        long actualActionEnd = phaseStart.GetProperty("actionEnd").GetInt64();

        // Allow for minor timing differences (e.g. 500ms) between instances
        // This is necessary because both the internal session IngameClass and the test's IngameClass
        // react to the same events and start their own timers.
        Assert.True(
            Math.Abs(expectedPhaseEnd - actualPhaseEnd) <= 500,
            $"PhaseEnd mismatch. Expected around {expectedPhaseEnd}, but got {actualPhaseEnd}"
        );
        Assert.True(
            Math.Abs(expectedActionEnd - actualActionEnd) <= 500,
            $"ActionEnd mismatch. Expected around {expectedActionEnd}, but got {actualActionEnd}"
        );
    }

    [Fact]
    public async Task SpectatorJoining_ReceivesCorrectSyncData()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = (IngameClass)typeof(Session).GetField("_ingame", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session)!;
        await session.AddPlayerAsync(
            Helpers.CreateTestConnectedClient(Guid.NewGuid(), session.Id, "P1", PlayerRole.PLAYER)
        );
        await session.StartGame();

        // Act - Spectator joins mid-game
        var socketSpec = new FakeWebSocket();
        var clientSpec = Helpers.CreateTestConnectedClient(
            Guid.NewGuid(),
            session.Id,
            "S1",
            PlayerRole.SPECTATOR,
            socketSpec
        );
        await session.AddPlayerAsync(clientSpec);

        // Assert
        Assert.Contains(socketSpec.SentMessages, m => m.Contains("GAMESTATE"));
        Assert.Contains(socketSpec.SentMessages, m => m.Contains("PHASE_START"));

        var phaseStartMsg = socketSpec.SentMessages.First(m => m.Contains("PHASE_START"));
        Assert.Contains("\"phase\":\"SUPPLY_PHASE\"", phaseStartMsg);
    }

    [Fact]
    public async Task ReconnectingPlayer_ReceivesPausedMessage_IfPaused()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = (IngameClass)typeof(Session).GetField("_ingame", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session)!;
        var player1Id = Guid.NewGuid();
        var client1 = Helpers.CreateTestConnectedClient(
            player1Id,
            session.Id,
            "P1",
            PlayerRole.PLAYER
        );
        await session.AddPlayerAsync(client1);
        await session.StartGame();

        // Pause
        await ingame.PauseManager.HandlePauseRequestAsync(
            client1,
            new PauseRequestData { Pause = true }
        );
        await ingame.TransitionToPhase(PhaseType.PLACEMENT_PHASE);

        // Act - Reconnect
        var socketReconnect = new FakeWebSocket();
        var clientReconnect = Helpers.CreateTestConnectedClient(
            player1Id,
            session.Id,
            "P1",
            PlayerRole.PLAYER,
            socketReconnect
        );
        await session.ReconnectPlayerAsync(clientReconnect);

        // Assert
        Assert.Contains(socketReconnect.SentMessages, m => m.Contains("GAMESTATE"));
        Assert.Contains(socketReconnect.SentMessages, m => m.Contains("PHASE_START"));
        Assert.Contains(socketReconnect.SentMessages, m => m.Contains("PAUSED"));

        var pauseMsg = socketReconnect.SentMessages.First(m => m.Contains("PAUSED"));
        Assert.Contains("\"paused\":true", pauseMsg);
    }
}
