using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Lobby;

/// <summary>
/// Represents a player within a lobby, wrapping a <see cref="ConnectedClient"/>
/// and tracking their lobby-specific state such as character selection.
/// </summary>
public class LobbyPlayer
{
    /// <summary>
    /// Gets the underlying <see cref="ConnectedClient"/> for this player.
    /// </summary>
    public ConnectedClient Client { get; private set; }

    /// <summary>
    /// Gets or sets the <see cref="CharacterType"/> currently selected by the player.
    /// </summary>
    public CharacterType SelectedCharacter { get; set; } = CharacterType.NONE;

    /// <summary>
    /// Gets or sets the ready state of the player.
    /// </summary>
    public bool IsReady { get; set; } = false;

    /// <summary>
    /// Initializes a new instance of the <see cref="LobbyPlayer"/> class.
    /// </summary>
    /// <param name="client">The <see cref="ConnectedClient"/> to be wrapped.</param>
    public LobbyPlayer(ConnectedClient client)
    {
        Client = client;
    }

    /// <summary>
    /// Reconnects the new <see cref="ConnectedClient"/> to this <see cref="LobbyPlayer"/> instance.
    /// </summary>
    /// <param name="client">The <see cref="ConnectedClient"/> to be reconnected.</param>
    public void ReconnectClient(ConnectedClient client)
    {
        this.Client = client;
    }
}
