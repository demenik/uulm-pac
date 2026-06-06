namespace PomomonAI.Core;

/// <summary>
/// Represents the general network and lifecycle state of the AI client.
/// </summary>
public enum ClientState
{
    /// <summary> The client is not connected to the server. </summary>
    Disconnected,

    /// <summary> The client is attempting to establish a WebSocket connection. </summary>
    Connecting,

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
