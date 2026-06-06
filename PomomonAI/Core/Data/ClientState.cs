using PomomonAI.Core.Data;
using PomomonShared.Models;

namespace PomomonAI.Core;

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
    /// The current state of the AI player including owned Berries and any other relevant game data.
    /// </summary>
    public AIPlayerState AiPlayerState { get; set; } = new AIPlayerState();

    /// <summary>
    /// A dictionary mapping enemy player IDs to their current state.
    /// </summary>
    public Dictionary<Guid, EnemyState> Enemies { get; set; } = new();

    /// <summary>
    /// Resets the state of all enemy players by clearing the dictionary.
    /// </summary>
    public void ResetEnemies()
    {
        Enemies.Clear();
    }
}

/// <summary>
/// A dataclass for enemy clients.
/// </summary>
public class EnemyState
{
    /// <summary> </summary>
    public Guid PlayerId { get; set; } = Guid.Empty;

    /// <summary> </summary>
    public Dictionary<Guid, Pom> OwnedPoms { get; set; } = new();

    /// <summary> </summary>
    public int OwnedBerries { get; set; }

    /// <summary> </summary>
    public int Spent { get; set; }

    /// <summary> </summary>
    public int Gained { get; set; }

}

