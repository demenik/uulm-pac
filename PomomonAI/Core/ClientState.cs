namespace PomomonAI.Core;

using PomomonShared.Models;

/// <summary>
/// Represents the general network and lifecycle state of the AI client.
/// </summary>
public enum ClientStatus
{
    /// <summary> The client is not connected to the server. </summary>
    Disconnected,

    /// <summary> The client is attempting to establish a WebSocket connection. </summary>
    Connecting,

    /// <summary> The client is attempting to reconnect to a session. </summary>
    Reconnecting,

    /// <summary> The client is fetching available sessions from the server. </summary>
    FetchingLobbies,

    /// <summary> The client has selected a lobby and is attempting to join. </summary>
    JoiningLobby,

    /// <summary> The client has successfully joined a lobby and is waiting for the game to start. </summary>
    InLobby,

    /// <summary> The client is currently participating in an active game. </summary>
    InGame,

    /// <summary> The client encountered a fatal error and cannot proceed. </summary>
    Error,
}

/// <summary>
/// Represents the complete state of the client, including its connection status and session data.
/// </summary>
public class ClientState
{
    /// <summary>
    /// Gets or sets the current client status.
    /// </summary>
    public ClientStatus Status { get; set; } = ClientStatus.Disconnected;

    /// <summary>
    /// The unique identifier assigned to this player by the server upon joining a session.
    /// </summary>
    public Guid? PlayerId { get; set; }

    /// <summary>
    /// The token used to reconnect to a session if the connection is lost.
    /// </summary>
    public Guid? ReconnectToken { get; set; }

    /// <summary>
    /// The unique identifier of the session the client is connected to or trying to reconnect to.
    /// </summary>
    public Guid? SessionId { get; set; }

    /// <summary>
    /// Gets or sets the match configuration for the current session.
    /// </summary>
    public MatchConfig? MatchConfig { get; set; }

    /// <summary>
    /// Gets or sets the board configuration for the current session.
    /// </summary>
    public BoardConfig? BoardConfig { get; set; }

    /// <summary>
    /// A cache of all players in the session, updated when PLAYER_INFO is received.
    /// </summary>
    public List<PlayerEntry> Players { get; set; } = new List<PlayerEntry>();
}
