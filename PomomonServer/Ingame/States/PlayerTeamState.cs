using System.Collections.Concurrent;
using PomomonShared.Models;

namespace PomomonServer.Ingame.States;

/// <summary>
/// Represents the state of a single player's team within a specific territory.
/// Stores individual Pom objects for precise tracking.
/// </summary>
public class PlayerTeamState
{
    /// <summary>
    /// Stores the Poms for this player in this territory, indexed by their unique ID.
    /// </summary>
    public ConcurrentDictionary<Guid, Pom> Poms { get; } = new();

    /// <summary>
    /// Gets the total number of Poms across all types for this player in this territory.
    /// </summary>
    public int TotalCount => Poms.Count;

    /// <summary>
    /// Adds a Pom to the team.
    /// </summary>
    /// <param name="pom">The Pom object to add.</param>
    public void AddPom(Pom pom) => Poms[pom.PomId] = pom;


    /// <summary>
    /// Removes a Pom from the team by its ID.
    /// </summary>
    /// <param name="pomId">The ID of the Pom to remove.</param>
    /// <returns>True if the Pom was found and removed, false otherwise.</returns>
    public bool RemovePom(Guid pomId)
    {
        return Poms.TryRemove(pomId, out _);
    }

    /// <summary>
    /// Returns the number of Poms of a specific type for this player in this territory.
    /// </summary>
    /// <param name="type">The Pom type to query.</param>
    /// <returns>The number of poms of this type.</returns>
    public int GetCountByType(PomType type) => Poms.Values.Count(p => p.Type == type);
}
