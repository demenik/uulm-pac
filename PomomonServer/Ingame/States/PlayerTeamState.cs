using PomomonServer.Models;

namespace PomomonServer.Ingame;

/// <summary>
/// Represents the state of a single player's team within a specific territory.
/// </summary>
public class PlayerTeamState
{
    /// <summary>
    /// Stores the number of Poms for each type in this team.
    /// </summary>
    public Dictionary<PomType, int> TypeCounts { get; } = new();

    /// <summary>
    /// Gets the total number of Poms across all types for this player in this territory.
    /// </summary>
    public int TotalCount => TypeCounts.Values.Sum();

    /// <summary>
    /// Adds a Pom of the specified type.
    /// </summary>
    /// <param name="type">The type of Pom to add.</param>
    public void AddPom(PomType type)
    {
        TypeCounts[type] = TypeCounts.GetValueOrDefault(type, 0) + 1;
    }

    /// <summary>
    /// Removes a Pom of the specified type.
    /// </summary>
    /// <param name="type">The type of Pom to remove.</param>
    /// <returns>True if a Pom was removed, false if none existed.</returns>
    public bool RemovePom(PomType type)
    {
        if (!TypeCounts.TryGetValue(type, out var count))
            return false;

        if (count <= 1)
            TypeCounts.Remove(type);
        else
            TypeCounts[type] = count - 1;

        return true;
    }

    /// <summary>
    /// Returns the number of Poms of a specific type for this player.
    /// </summary>
    /// <param name="type">The Pom type to query.</param>
    /// <returns>The number of poms of this type.</returns>
    public int GetCountByType(PomType type) => TypeCounts.GetValueOrDefault(type, 0);
}
