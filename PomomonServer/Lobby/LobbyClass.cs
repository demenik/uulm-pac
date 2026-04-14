using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Lobby;

/// <summary>
/// Represents the lobby state and behavior for a session. The lobby is responsible for
/// the logic behind each lobby.
/// </summary>
public class LobbyClass
{
    private readonly Session _session;

    /// <summary>
    /// Initializes a new instance of the <see cref="LobbyClass"/> class and sets up event handlers for player join, leave, and reconnect events.
    /// </summary>
    public LobbyClass(Session session)
    {
        _session = session;

        // TODO unsubscribe after leaving lobby

        _session.OnPlayerJoined += BroadcastLobbyStateAsync;
        _session.OnPlayerLeft += BroadcastLobbyStateAsync;
        _session.OnPlayerReconnected += BroadcastLobbyStateAsync;

        _session.OnPlayerMessage += PlayerSentMessage;
    }

    /// <summary>
    /// Gives the lobby the ability to broadcast the current lobby state to all connected clients whenever a player joins, leaves,
    /// or reconnects through events.
    /// </summary>
    private async Task BroadcastLobbyStateAsync<T>(T _)
    {
        var lobbyState = new PlayerInfoData
        {
            // TODO: TimerStart, RoomId, ChatUrl
            TimerStart = 0,
            SessionId = _session.Id,
            MaxPlayers = _session.BoardConfig.MaxPlayers,
            RoomId = Guid.Empty,
            ChatUrl = "0x7e.de",
            Players = _session
                .Players.ToList()
                .Where(p => p.Role is PlayerRole.PLAYER or PlayerRole.AI)
                .Select(p => new PlayerEntry
                {
                    PlayerId = p.PlayerId,
                    Name = p.Name,
                    Role = p.Role,
                    Character = CharacterType.NONE, // TODO: Character selection and ready state
                    Ready = false,
                })
                .ToList(),
            Spectators = _session
                .Players.ToList()
                .Where(p => p.Role == PlayerRole.SPECTATOR)
                .Select(p => p.Name)
                .ToList(),
            GameRunning = _session.IsGameRunning,
        };

        await _session.BroadcastMessage(lobbyState);
    }

    private async Task PlayerSentMessage(ConnectedClient client, object payload)
    {
        switch (payload)
        {
            default:
                await client.SendErrorAsync(
                    ErrorCode.FORBIDDEN_PHASE_ACTION,
                    "This message is not allowed at this time."
                );
                break;
        }
    }
}
