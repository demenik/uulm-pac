using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a FIGHT_UPDATE message.
    /// Broadcast by the server to communicate the sequence and results of all combats.
    /// </summary>
    public class FightUpdateData
    {
        /// <summary>
        /// Gets or sets the list of combats performed during this phase.
        /// The order of the list determines the sequence of execution.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("attacks")]
        public required List<AttackEntry> Attacks { get; set; }
    }

    /// <summary>
    /// Describes a single combat encounter between an attacker and a target.
    /// </summary>
    public class AttackEntry
    {
        /// <summary>
        /// Gets or sets the player ID of the attacker.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("attacker")]
        public required Guid Attacker { get; set; }

        /// <summary>
        /// Gets or sets the player ID of the target (defender).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("target")]
        public required Guid Target { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate where the combat takes place.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("x")]
        public required int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate where the combat takes place.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("y")]
        public required int Y { get; set; }

        /// <summary>
        /// Gets or sets the IDs of the Poms that survived the combat.
        /// Any Pom at this coordinate belonging to the attacker or target not in this list is removed.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("poms")]
        public required List<Guid> Poms { get; set; }
    }
}
