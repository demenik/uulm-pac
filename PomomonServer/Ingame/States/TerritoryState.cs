using System.Collections.Concurrent;

namespace PomomonServer.Ingame.States;

/// <summary>
/// Represents the state of a specific territory on the board, containing multiple player teams.
/// </summary>
public class TerritoryState
{
    /// <summary>
    /// Maps Player IDs to their specific team state in this territory.
    /// </summary>
    public ConcurrentDictionary<Guid, PlayerTeamState> Teams { get; } = new();

    /// <summary>
    /// Gets or sets the ID of the player who currently owns this territory.
    /// </summary>
    public Guid? OwnerPlayerId { get; set; } // TODO: Maybe add it to BoardState Territories as second value in a tuple?

    /// <summary>
    /// Returns the team state for a player, creating it if it doesn't exist.
    /// </summary>
    /// <param name="playerId">The ID of the player.</param>
    /// <returns>The player's team state.</returns>
    public PlayerTeamState GetOrCreateTeam(Guid playerId)
    {
        if (!Teams.TryGetValue(playerId, out var team))
        {
            team = new PlayerTeamState();
            Teams[playerId] = team;
        }
        return team;
    }

    /// <summary>
    /// Removes a player's team entry from this territory.
    /// </summary>
    /// <param name="playerId">The ID of the player whose team should be removed.</param>
    public void RemoveTeam(Guid playerId) => Teams.TryRemove(playerId, out _);

    // TODO: Add support for field-specific items (e.g. Berries)
}
