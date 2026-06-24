using PomomonAI.Configuration;
using PomomonAI.Network;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

/// <summary>
/// A central service managing session selection logic.
/// </summary>
public class SessionManager
{
    private readonly AIConfig _config;
    private readonly ServerConnectionService _network;
    private readonly LobbyManager _lobbyManager;
    private readonly GameManager _gameManager;
    private readonly GameStatisticsTracker _statsTracker;

    /// <summary>
    /// Gets or sets the action to perform when a fatal error occurs and the application needs to exit.
    /// By default, this calls Environment.Exit.
    /// </summary>
    public Action<int> ExitHandler { get; set; } = Environment.Exit;

    /// <inheritdoc />
    public ClientState State { get; private set; } = new ClientState();

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionManager"/> class.
    /// </summary>
    /// <param name="config">The AI configuration.</param>
    /// <param name="networkService">The server connection service.</param>
    /// <param name="statsTracker">The game statistics tracker.</param>
    public SessionManager(
        AIConfig config,
        ServerConnectionService networkService,
        GameStatisticsTracker statsTracker
    )
    {
        _config = config;
        _network = networkService;
        _statsTracker = statsTracker;
        _lobbyManager = new LobbyManager(_config, _network, State);
        _gameManager = new GameManager(State, _network, _config, _statsTracker);
    }

    /// <summary>
    /// Starts the AI state loop, handling reconnections autonomously.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await _network.RunAsync(OnConnectedAsync, OnMessageReceivedAsync, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                Log.Info("[State] Waiting 5 seconds before attempting to reconnect...");
                try
                {
                    await Task.Delay(5000, cancellationToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Called when the WebSocket connection is successfully opened.
    /// </summary>
    private async Task OnConnectedAsync()
    {
        State.Status = ClientStatus.Connecting;
        Log.Info("[State] Connected. Checking if a reconnect is possible...");

        if (State.ReconnectToken.HasValue && State.PlayerId.HasValue && State.SessionId.HasValue)
        {
            State.Status = ClientStatus.Reconnecting;
            Log.Debug($"[State] Sending RECONNECT for session '{State.SessionId.Value}'...");
            await _network.SendMessageAsync(
                new ReconnectData
                {
                    PlayerId = State.PlayerId.Value,
                    SessionId = State.SessionId.Value,
                    ReconnectToken = State.ReconnectToken.Value,
                }
            );
        }
        else
        {
            State.Status = ClientStatus.FetchingLobbies;
            Log.Debug("[State] Sending HELLO_SERVER to fetch lobbies...");
            await _network.SendMessageAsync(new HelloServerData());
        }
    }

    private async Task OnMessageReceivedAsync(MessageType type, object payload)
    {
        try
        {
            if (State.Status == ClientStatus.InLobby) //TODO: change to switches?
            {
                if (type == MessageType.GAME_START)
                {
                    State.Status = ClientStatus.InGame;
                    _gameManager.Reset();
                    Log.Info("[State] Game started! Transitioning to InGame state.");
                    return;
                }

                if (
                    type == MessageType.GAMESTATE
                    || type == MessageType.PHASE_START
                    || type == MessageType.SUPPLY_UPDATE
                    || type == MessageType.PLACE_UPDATE
                    || type == MessageType.MOVE_UPDATE
                    || type == MessageType.FIGHT_UPDATE
                )
                {
                    State.Status = ClientStatus.InGame;
                    _gameManager.Reset();
                    Log.Info($"[State] Received {type} while in lobby. Transitioning to InGame state.");
                }
                else
                {
                    await _lobbyManager.HandleMessageAsync(type, payload);
                    return;
                }
            }
            if (State.Status == ClientStatus.InGame)
            {
                if (type == MessageType.VICTORY)
                {
                    if (payload is VictoryData victory)
                    {
                        _gameManager.CompleteStats();
                        _statsTracker.GameWon = (victory.PomomonArenaChampion == State.PlayerId);
                        _statsTracker.WinReason = victory.WinReason.ToString();

                        if (victory.PomomonArenaChampion == State.PlayerId)
                            Log.Success($"[State] Match ended (VICTORY) - Reason: {victory.WinReason}");
                        else
                        {
                            var winner = State.Players.Find(p => p.PlayerId == victory.PomomonArenaChampion);
                            string winnerInfo = winner != null ? $"{winner.Name} ({winner.Character})" : victory.PomomonArenaChampion.ToString();
                            Log.Error($"[State] Match ended (LOST) - Winner: {winnerInfo} - Reason: {victory.WinReason}");
                        }
                    }
                    else
                        Log.Info("[State] Match ended");

                    _gameManager.SaveStatistics();
                    _statsTracker.Commit();

                    ClearSessionData();

                    if (_config.SessionId.HasValue)
                    {
                        Log.Info("[State] Session finished. Terminating AI.");
                        State.Status = ClientStatus.Disconnected;
                        ExitHandler(0);
                    }
                    else
                    {
                        Log.Info("[State] Session finished. Leaving session to look for a new one...");
                        State.Status = ClientStatus.FetchingLobbies;
                        ResetState();
                        await _network.SendMessageAsync(new LeaveSessionData());
                    }
                    return;
                }

                await _gameManager.HandleMessageAsync(type, payload);
                return;
            }

            switch (type)
            {
                case MessageType.HELLO_CLIENT:
                    if (payload is HelloClientData helloClientData)
                        await HandleHelloClientAsync(helloClientData);
                    break;
                case MessageType.CONNECTED:
                    if (payload is ConnectedData connectedData)
                        HandleConnected(connectedData);
                    break;
                case MessageType.ERROR:
                    if (payload is ErrorData errorData)
                        HandleError(errorData);
                    break;
                case MessageType.GAMESTATE:
                    State.Status = ClientStatus.InGame;
                    Log.Info("[State] Received GAMESTATE. Transitioning to InGame state.");
                    await _gameManager.HandleMessageAsync(type, payload);
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[State] Error handling message of type {type}: {ex.Message}");
        }
    }

    private async Task HandleHelloClientAsync(HelloClientData data)
    {
        if (State.Status != ClientStatus.FetchingLobbies)
            return;

        if (_config.SessionId.HasValue)
        {
            // Explicit Session ID
            var targetSession = data.Sessions.FirstOrDefault(s =>
                s.SessionId == _config.SessionId.Value
            );
            if (targetSession == null)
            {
                Log.Error(
                    $"[State] Fatal: Explicit Session ID '{_config.SessionId.Value}' was not found on the server. Exiting."
                );
                State.Status = ClientStatus.Error;
                ExitHandler(1);
                return;
            }

            await JoinSessionAsync(targetSession);
        }
        else
        {
            // Algorithmic selection
            // 1. Not running
            // 2. Not full
            // 3. Least players, but preferably > 0
            var availableSessions = data
                .Sessions.Where(s => !s.GameRunning && s.ConnectedPlayers < s.MaxPlayers)
                .ToList();

            if (availableSessions.Count == 0)
            {
                Log.Warning(
                    "[State] No available lobbies found. Disconnecting and waiting before retry..."
                );
                await TriggerRetryAsync();
                return;
            }

            // Find lobby with least players, but preferably > 0.
            var bestSession = availableSessions
                .OrderBy(s => s.ConnectedPlayers == 0 ? int.MaxValue : s.ConnectedPlayers)
                .First();

            Log.Info(
                $"[State] Algorithm selected lobby '{bestSession.SessionId}' ({bestSession.ConnectedPlayers}/{bestSession.MaxPlayers} players)."
            );

            await JoinSessionAsync(bestSession);
        }
    }

    private async Task JoinSessionAsync(SessionInfo sessionInfo)
    {
        State.Status = ClientStatus.JoiningLobby;
        State.SessionId = sessionInfo.SessionId;
        State.BoardConfig = sessionInfo.BoardConfig;
        State.MatchConfig = sessionInfo.GameConfig;
        Log.Debug($"[State] Sending CONNECT for session '{sessionInfo.SessionId}'...");

        if (_network != null)
        {
            await _network.SendMessageAsync(
                new ConnectData
                {
                    Name = _config.Name,
                    Role = PlayerRole.AI,
                    SessionId = sessionInfo.SessionId,
                }
            );
        }
    }

    private void HandleConnected(ConnectedData data)
    {
        bool wasReconnecting = State.Status == ClientStatus.Reconnecting;

        if (State.Status == ClientStatus.JoiningLobby || State.Status == ClientStatus.Reconnecting)
        {
            State.Status = ClientStatus.InLobby;
            State.PlayerId = data.PlayerId;
            State.ReconnectToken = data.ReconnectToken;
            Log.Info($"[State] Successfully joined session! Assigned PlayerId: {data.PlayerId}");

            if (!wasReconnecting)
                ResetState();
        }
    }

    private void HandleError(ErrorData data)
    {
        Log.Error($"[State] Received server error: {data.Code} - {data.Reason}");

        bool isReconnectError = data.Code switch
        {
            ErrorCode.RECONNECT_TOKEN_DOESNT_EXIST => true,
            ErrorCode.PLAYER_DOESNT_EXIST => true,
            ErrorCode.SESSION_DOESNT_EXIST => true,
            ErrorCode.KICKED => true,
            _ => false
        };

        if (State.Status == ClientStatus.Reconnecting && isReconnectError)
        {
            Log.Warning("[State] Reconnect failed or was rejected. Falling back to clean join.");
            ClearSessionData();

            if (_config.SessionId.HasValue)
            {
                Log.Info("[State] Falling back to explicitly provided session...");
                State.SessionId = _config.SessionId.Value;
            }

            _ = TriggerRetryAsync();
            return;
        }

        bool isLobbyJoinError = data.Code switch
        {
            ErrorCode.SESSION_DOESNT_EXIST => true,
            ErrorCode.GAME_ALREADY_RUNNING => true,
            ErrorCode.MAX_PLAYER_COUNT_REACHED => true,
            ErrorCode.NAME_ALREADY_TAKEN => true,
            ErrorCode.ALREADY_CONNECTED => true,
            ErrorCode.KICKED => true,
            _ => false
        };

        if (isLobbyJoinError)
        {
            if (_config.SessionId.HasValue)
            {
                Log.Error("[State] Fatal error while connecting to explicitly provided session. Exiting.");
                State.Status = ClientStatus.Error;
                ExitHandler(1);
            }
            else
            {
                Log.Info("[State] Failed to connect to selected lobby. Retrying...");
                _ = TriggerRetryAsync(); // Run in background to avoid blocking
            }
        }
    }

    private async Task TriggerRetryAsync()
    {
        State.Status = ClientStatus.Disconnected;
        await _network.ForceDisconnectAndRetryAsync();
    }

    private void ResetState()
    {
        Log.Info("[State] Resetting internal state...");
        _lobbyManager.Reset();
    }

    private void ClearSessionData()
    {
        State.ReconnectToken = null;
        State.PlayerId = null;
        State.SessionId = null;
        State.MatchConfig = null;
        State.BoardConfig = null;
        State.Players.Clear();
    }
}
