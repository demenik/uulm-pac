using System.Collections.Concurrent;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Represents a player within a running game, wrapping a <see cref="ConnectedClient"/>
/// and tracking their ingame-specific state.
/// </summary>
public class IngamePlayer
{
    /// <summary>
    /// Gets the underlying <see cref="ConnectedClient"/> for this player.
    /// </summary>
    public ConnectedClient Client { get; private set; }

    /// <summary>
    /// Gets or sets the current amount of berries owned by the player.
    /// </summary>
    // TODO: Replace with actual berry logic from "Initial-Ressourcen-Vergabe" issue
    public int Berries { get; set; } = 0;

    /// <summary>
    /// Gets or sets a value indicating whether this player is ready for the next phase.
    /// </summary>
    public bool IsReady { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="IngamePlayer"/> class.
    /// </summary>
    /// <param name="client">The <see cref="ConnectedClient"/> to be wrapped.</param>
    public IngamePlayer(ConnectedClient client) => Client = client;

    /// <summary>
    /// Reconnects the new <see cref="ConnectedClient"/> to this <see cref="IngamePlayer"/> instance.
    /// </summary>
    /// <param name="client">The <see cref="ConnectedClient"/> to be reconnected.</param>
    public void ReconnectClient(ConnectedClient client) => this.Client = client;
}
