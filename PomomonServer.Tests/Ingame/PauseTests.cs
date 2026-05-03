using System.Reflection;
using PomomonServer.Ingame;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

/// <summary>
/// A testable wrapper for the Session class to expose internal message handling.
/// </summary>
public class TestableSession : Session
{
    public TestableSession(
        Guid id,
        MatchConfig matchConfig,
        BoardConfig boardConfig,
        int messageLimitPerSecond
    )
        : base(id, matchConfig, boardConfig, messageLimitPerSecond) { }

    /// <summary>
    /// Manually triggers the OnPlayerMessage event for testing purposes.
    /// Awaits all subscribers to ensure exceptions are propagated.
    /// </summary>
    public async Task TriggerPlayerMessage(ConnectedClient client, object payload)
    {
        var field = typeof(Session).GetField(
            "OnPlayerMessage",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var handler = (MessageRecievedHandler)field!.GetValue(this)!;

        var tasks = handler
            .GetInvocationList()
            .Cast<MessageRecievedHandler>()
            .Select(h => h(client, payload));

        await Task.WhenAll(tasks);
    }
}

public class PauseTests
{
    private readonly TestableSession _session;
    private readonly IngameClass _ingame;

    private readonly ConnectedClient _playerA;
    private readonly ConnectedClient _playerB;
    private readonly ConnectedClient _aiClient;
    private readonly ConnectedClient _spectator;

    private readonly FakeWebSocket _socketA = new();
    private readonly FakeWebSocket _socketB = new();
    private readonly FakeWebSocket _socketAI = new();
    private readonly FakeWebSocket _socketSpec = new();

    public PauseTests()
    {
        var board = BoardConfig.Default;
        _session = new TestableSession(Guid.NewGuid(), MatchConfig.Default, board, 100);
        _session.MatchConfig.Durations.Supply = 10000;

        var field = typeof(Session).GetField(
            "OnPlayerMessage",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var handler = (MessageRecievedHandler)field!.GetValue(_session)!;
        _ingame = (IngameClass)handler.Target!;

        _playerA = new ConnectedClient(
            Guid.NewGuid(),
            _session.Id,
            "PlayerA",
            PlayerRole.PLAYER,
            _socketA,
            null!
        );
        _playerB = new ConnectedClient(
            Guid.NewGuid(),
            _session.Id,
            "PlayerB",
            PlayerRole.PLAYER,
            _socketB,
            null!
        );
        _aiClient = new ConnectedClient(
            Guid.NewGuid(),
            _session.Id,
            "AI",
            PlayerRole.AI,
            _socketAI,
            null!
        );
        _spectator = new ConnectedClient(
            Guid.NewGuid(),
            _session.Id,
            "Spectator",
            PlayerRole.SPECTATOR,
            _socketSpec,
            null!
        );

        _session.AddPlayerAsync(_playerA).Wait();
        _session.AddPlayerAsync(_playerB).Wait();
        _session.AddPlayerAsync(_aiClient).Wait();
        _session.AddPlayerAsync(_spectator).Wait();

        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var ingamePlayers = (System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>)
            ingamePlayersField!.GetValue(_ingame)!;
        ingamePlayers.TryAdd(_playerA.PlayerId, new IngamePlayer(_playerA));
        ingamePlayers.TryAdd(_playerB.PlayerId, new IngamePlayer(_playerB));
    }

    [Fact]
    public async Task HandlePauseRequest_SetsRequested_WhenRequestedByPlayer()
    {
        // Arrange
        var pauseRequest = new PauseRequestData { Pause = true };

        // Act
        await _ingame.PauseManager.HandlePauseRequestAsync(_playerA, pauseRequest);

        // Assert
        Assert.True(_ingame.PauseManager.PauseRequested);
        Assert.False(_ingame.PauseManager.IsPaused);
    }

    [Fact]
    public async Task HandlePauseRequest_SendsError_WhenRequestedByAI()
    {
        // Arrange
        var pauseRequest = new PauseRequestData { Pause = true };

        // Act
        await _ingame.PauseManager.HandlePauseRequestAsync(_aiClient, pauseRequest);

        // Assert
        Assert.False(_ingame.PauseManager.PauseRequested);
        Assert.False(_ingame.PauseManager.IsPaused);
        Assert.Contains(_socketAI.SentMessages, m => m.Contains("AI_UNABLE_TO_PAUSE"));
    }

    [Fact]
    public async Task HandlePauseRequest_SendsError_WhenRequestedBySpectator()
    {
        // Arrange
        var pauseRequest = new PauseRequestData { Pause = true };

        // Act
        await _ingame.PauseManager.HandlePauseRequestAsync(_spectator, pauseRequest);

        // Assert
        Assert.False(_ingame.PauseManager.PauseRequested);
        Assert.False(_ingame.PauseManager.IsPaused);
        Assert.Contains(_socketSpec.SentMessages, m => m.Contains("SPECTATORS_UNABLE_TO_PAUSE"));
    }

    [Fact]
    public async Task TransitionToPhase_PausesGame_IfRequested()
    {
        // Arrange
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );
        Assert.True(_ingame.PauseManager.PauseRequested);
        Assert.False(_ingame.PauseManager.IsPaused);

        // Act
        await _ingame.TransitionToPhase(PhaseType.MOVEMENT_PHASE);

        // Assert
        Assert.True(_ingame.PauseManager.IsPaused);
        // Should have sent PAUSED message
        Assert.Contains(_socketA.SentMessages, m => m.Contains("PAUSED") && m.Contains("true"));
    }

    [Fact]
    public async Task HandlePauseRequest_ResumesGame_WhenActuallyPaused()
    {
        // Arrange
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );
        await _ingame.TransitionToPhase(PhaseType.SUPPLY_PHASE);
        Assert.True(_ingame.PauseManager.IsPaused);

        // Act - Resume by Player B
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerB,
            new PauseRequestData { Pause = false }
        );

        // Assert
        Assert.False(_ingame.PauseManager.IsPaused);
        Assert.False(_ingame.PauseManager.PauseRequested);
        // Should have sent PAUSED(false) and transitioned to phase
        Assert.Contains(_socketA.SentMessages, m => m.Contains("PAUSED") && m.Contains("false"));
        Assert.Contains(_socketA.SentMessages, m => m.Contains("PHASE_START"));
    }

    [Fact]
    public async Task PlayerSentMessage_ThrowsException_WhenGameIsPaused()
    {
        // Arrange
        _session.IsGameRunning = true;
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );
        await _ingame.TransitionToPhase(PhaseType.PLACEMENT_PHASE);
        Assert.True(_ingame.PauseManager.IsPaused);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _session.TriggerPlayerMessage(_playerA, new PomPlacementData { Placements = [] })
        );

        Assert.Equal(ErrorCode.CANT_DO_ACTION_WHILE_PAUSED, exception.ErrorCode);
    }

    [Fact]
    public async Task HandlePauseRequest_InLobby_ThrowsError()
    {
        // Arrange
        _session.IsGameRunning = false;
        var pauseRequest = new PauseRequestData { Pause = true };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _session.TriggerPlayerMessage(_playerA, pauseRequest)
        );

        Assert.Equal(ErrorCode.CANT_PAUSE_IN_LOBBY, exception.ErrorCode);
    }

    [Fact]
    public async Task CancelPendingPause_BeforeTransition()
    {
        // Arrange
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );
        Assert.True(_ingame.PauseManager.PauseRequested);

        // Act - Unpause before transition
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = false }
        );

        // Assert
        Assert.False(_ingame.PauseManager.PauseRequested);
        Assert.False(_ingame.PauseManager.IsPaused);

        // Transition should NOT pause
        await _ingame.TransitionToPhase(PhaseType.SUPPLY_PHASE);
        Assert.False(_ingame.PauseManager.IsPaused);
    }
}
