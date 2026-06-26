using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

public partial class SessionManager
{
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
}
