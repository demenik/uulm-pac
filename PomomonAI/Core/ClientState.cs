namespace PomomonAI.Core;

/// <summary>
/// Represents the general network and lifecycle state of the AI client.
/// </summary>
public enum ClientState
{
    Disconnected,
    Connecting,
    FetchingLobbies,
    JoiningLobby,
    InLobby,
    InGame,
    Error,
}
