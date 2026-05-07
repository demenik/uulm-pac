using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Simple coordinate pair representing a position on the grid.
    /// </summary>
    public class Coordinate
    {
        /// <summary>
        /// Gets or sets the X-position.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("x")]
        public required int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-position.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("y")]
        public required int Y { get; set; }
    }
}
