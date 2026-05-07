using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a POM_FIGHT message.
    /// Sent by the client to initiate attacks against other players on specific tiles.
    /// </summary>
    public class PomFightData
    {
        /// <summary>
        /// Gets or sets the list of intended attacks for the current combat phase.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("attacks")]
        public required List<FightRequestEntry> Attacks { get; set; }
    }

    /// <summary>
    /// Describes an attack declaration against a specific target at a specific location.
    /// </summary>
    public class FightRequestEntry
    {
        /// <summary>
        /// Gets or sets the player ID of the defender being attacked.
        /// Must not be the sender's own player ID.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("target")]
        public required Guid Target { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate of the territory where the fight shall occur.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("x")]
        public required int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the territory where the fight shall occur.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("y")]
        public required int Y { get; set; }
    }
}
