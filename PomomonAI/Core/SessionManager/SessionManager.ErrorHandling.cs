using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

public partial class SessionManager
{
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

