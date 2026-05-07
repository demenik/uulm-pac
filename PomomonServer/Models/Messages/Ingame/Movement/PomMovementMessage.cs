using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a POM_MOVEMENT message.
    /// Sent by the client to submit all move requests for their Poms.
    /// </summary>
    public class PomMovementData
    {
        /// <summary>
        /// Gets or sets the list of individual move actions intended by the client.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("moves")]
        public required List<MoveEntry> Moves { get; set; }
    }

    /// <summary>
    /// Describes a single movement action for a specific Pom.
    /// </summary>
    public class MoveEntry
    {
        /// <summary>
        /// Gets or sets the unique identifier of the Pom to be moved.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("pomId")]
        public required Guid PomId { get; set; }

        /// <summary>
        /// Gets or sets the starting position of the Pom.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("from")]
        public required Coordinate From { get; set; }

        /// <summary>
        /// Gets or sets the target position of the Pom.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("to")]
        public required Coordinate To { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the movement uses a water route.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("waterRoute")]
        public bool WaterRoute { get; set; }
    }
}
