using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents a specific tile on the board and identifies its current owner.
    /// </summary>
    public class Territory
    {
        /// <summary>
        /// Gets or sets the ID of the player who owns this territory.
        /// Is null if the territory is unclaimed.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("ownerId")]
        public Guid? OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate of the territory field.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("x")]
        public int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the territory field.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("y")]
        public int Y { get; set; }
    }
}
