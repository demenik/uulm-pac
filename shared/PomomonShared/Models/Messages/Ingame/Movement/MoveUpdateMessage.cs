using System.Text.Json.Serialization;

namespace PomomonShared.Models;

/// <summary>
/// Represents the data payload for a MOVE_UPDATE message.
/// Broadcast by the server to all clients at the end of the movement phase.
/// </summary>
public class MoveUpdateData
{
    /// <summary>
    /// Gets or sets the list of Poms that moved during this phase, reflecting their updated coordinates.
    /// </summary>
    [JsonRequired]
    [JsonPropertyName("poms")]
    public required List<Pom> Poms { get; set; }

    /// <summary>
    /// Gets or sets the list of berry resource information for each player, reflecting costs of movement.
    /// </summary>
    [JsonRequired]
    [JsonPropertyName("berriesAmount")]
    public required List<BerryInfo> BerriesAmount { get; set; }

    /// <summary>
    /// Gets or sets the list of Poms stolen by Team-Z during this phase.
    /// </summary>
    [JsonPropertyName("lostPoms")]
    public required List<Pom> LostPoms { get; set; }
}
