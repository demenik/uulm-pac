using System.Reflection;
using PomomonServer.Ingame;
using PomomonServer.Lobby;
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
    /// Manually triggers the message received logic for testing purposes.
    /// </summary>
    public async Task TriggerPlayerMessage(ConnectedClient client, object payload)
    {
        var field = typeof(Session).GetField(
            "_clientMessageHandlers",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var handlers = (System.Collections.Concurrent.ConcurrentDictionary<Guid, MessageRecievedHandler>)field!.GetValue(this)!;

        if (handlers.TryGetValue(client.PlayerId, out var handler))
        {
            await handler(client, payload);
        }
    }
}

public class PauseTests
{
    private readonly TestableSession _session = new(
        Guid.NewGuid(),
        MatchConfig.Default,
        new BoardConfig { Tiles = [], WaterRoutes = [] },
        100
    );

    private readonly IngameClass _ingame;
    private readonly LobbyClass _lobby;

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
        _session.MatchConfig.Durations.Supply = 10000;

        _ingame = new IngameClass(_session);
        _lobby = new LobbyClass(_session);

        var ingameField = typeof(Session).GetField("_ingame", BindingFlags.NonPublic | BindingFlags.Instance);
        ingameField!.SetValue(_session, _ingame);
        var lobbyField = typeof(Session).GetField("_lobby", BindingFlags.NonPublic | BindingFlags.Instance);
        lobbyField!.SetValue(_session, _lobby);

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

        var playersField = typeof(Session).GetField("_players", BindingFlags.NonPublic | BindingFlags.Instance);
        var sessionPlayers = (System.Collections.Concurrent.ConcurrentDictionary<Guid, ConnectedClient>)playersField!.GetValue(_session)!;
        sessionPlayers.TryAdd(_playerA.PlayerId, _playerA);
        sessionPlayers.TryAdd(_playerB.PlayerId, _playerB);

        // Setup message handlers in Session
        var handlersField = typeof(Session).GetField("_clientMessageHandlers", BindingFlags.NonPublic | BindingFlags.Instance);
        var handlers = (System.Collections.Concurrent.ConcurrentDictionary<Guid, MessageRecievedHandler>)handlersField!.GetValue(_session)!;

        MessageRecievedHandler handler = async (ConnectedClient client, object payload) =>
        {
            if (_session.IsGameRunning)
                await _ingame.PlayerSentMessage(client, payload);
            else
                await _lobby.PlayerSentMessage(client, payload);
        };

        handlers.TryAdd(_playerA.PlayerId, handler);
        handlers.TryAdd(_playerB.PlayerId, handler);

        var field = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var players = (System.Collections.Concurrent.ConcurrentDictionary<Guid, IngamePlayer>)
            field!.GetValue(_ingame)!;
        players.TryAdd(_playerA.PlayerId, new IngamePlayer(_playerA));
        players.TryAdd(_playerB.PlayerId, new IngamePlayer(_playerB));

        _session.IsGameRunning = true;
    }

    [Fact]
    public async Task HandlePauseRequest_PausesGame_WhenRequestedByPlayer()
    {
        // Arrange
        _ingame.StartPhaseTimer(10000);
        var pauseRequest = new PauseRequestData { Pause = true };

        // Act
        await _ingame.PauseManager.HandlePauseRequestAsync(_playerA, pauseRequest);

        // Assert
        Assert.True(_ingame.PauseManager.IsPaused);
    }

    [Fact]
    public async Task HandlePauseRequest_SendsError_WhenRequestedByAI()
    {
        // Arrange
        var pauseRequest = new PauseRequestData { Pause = true };

        // Act
        await _ingame.PauseManager.HandlePauseRequestAsync(_aiClient, pauseRequest);

        // Assert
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
        Assert.False(_ingame.PauseManager.IsPaused);
        Assert.Contains(_socketSpec.SentMessages, m => m.Contains("SPECTATORS_UNABLE_TO_PAUSE"));
    }

    [Fact]
    public async Task HandlePauseRequest_ResumesByAnyPlayer()
    {
        // Arrange
        _ingame.StartPhaseTimer(10000);
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );
        Assert.True(_ingame.PauseManager.IsPaused);

        // Act - Resume by Player B
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerB,
            new PauseRequestData { Pause = false }
        );

        // Assert
        Assert.False(_ingame.PauseManager.IsPaused);
    }

    [Fact]
    public async Task PlayerSentMessage_ThrowsException_WhenGameIsPaused()
    {
        // Arrange
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            _session.TriggerPlayerMessage(_playerA, new ReadyData { Ready = true })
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
    public async Task HandlePauseRequest_TimerCalculation_StoresRemainingTime()
    {
        // Arrange
        int duration = 10000;
        _ingame.StartPhaseTimer(duration);

        // Wait a bit to have some elapsed time
        await Task.Delay(500);

        // Act
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );

        // Assert
        var field = typeof(PauseManager).GetField(
            "_remainingDurationMs",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        int remaining = (int)field!.GetValue(_ingame.PauseManager)!;

        // Remaining should be around 9500ms
        Assert.InRange(remaining, 9000, 9600);
    }

    [Fact]
    public async Task TransitionToPhase_ResetsPauseState()
    {
        // Arrange
        await _ingame.PauseManager.HandlePauseRequestAsync(
            _playerA,
            new PauseRequestData { Pause = true }
        );
        Assert.True(_ingame.PauseManager.IsPaused);

        // Act
        await _ingame.TransitionToPhase(PhaseType.MOVEMENT_PHASE);

        // Assert
        Assert.False(_ingame.PauseManager.IsPaused);
    }
}
