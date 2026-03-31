using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents a single Pomomon entity with its identity, ownership, and grid position.
    /// </summary>
    public class Pom
    {
        /// <summary>
        /// Gets or sets the unique identifier for this Pomomon. Assigned by the server.
        /// </summary>
        [JsonPropertyName("pomId")]
        public required Guid PomId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the player who currently owns this Pom.
        /// </summary>
        [JsonPropertyName("ownerId")]
        public required Guid OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the elemental type of the Pom (e.g., FIRE, WATER, PLANT).
        /// </summary>
        [JsonPropertyName("type")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required PomType Type { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate of the Pom on the board.
        /// </summary>
        [JsonPropertyName("x")]
        public int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the Pom on the board.
        /// </summary>
        [JsonPropertyName("y")]
        public int Y { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Pom was fed during the supply phase.
        /// </summary>
        [JsonPropertyName("fed")]
        public bool Fed { get; set; }
    }

    /// <summary>
    /// Defines the element types a Pom can be.
    /// </summary>
    public enum PomType
    {
        /// <summary>
        /// Water Pomomon Type.
        /// </summary>
        WATER,

        /// <summary>
        /// Plant Pomomon Type.
        /// </summary>
        PLANT,

        /// <summary>
        /// Fire Pomomon Type.
        /// </summary>
        FIRE,
    }
}
