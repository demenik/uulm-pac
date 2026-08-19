using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

public partial class SessionManager
{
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
}
