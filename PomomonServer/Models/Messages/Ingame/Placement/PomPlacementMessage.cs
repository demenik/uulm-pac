using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a POM_PLACEMENT message.
    /// Sent by the client to communicate all intended unit placements for the current phase.
    /// </summary>
    public class PomPlacementData
    {
        /// <summary>
        /// Gets or sets the list of placement requests, grouped by territory coordinates.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("placements")]
        public required List<PlacementEntry> Placements { get; set; }
    }

    /// <summary>
    /// Represents a placement request for a specific coordinate on the board.
    /// </summary>
    public class PlacementEntry
    {
        /// <summary>
        /// Gets or sets the X-coordinate of the target territory.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("x")]
        public required int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the target territory.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("y")]
        public required int Y { get; set; }

        /// <summary>
        /// Gets or sets the amount of Poms per type to be placed at this coordinate.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("amount")]
        public required PomAmount Amount { get; set; }
    }

    /// <summary>
    /// Specifies the number of Poms of each elemental type to be placed.
    /// </summary>
    public class PomAmount
    {
        /// <summary>
        /// Gets or sets the number of WATER-type Poms.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("WATER")]
        public int Water { get; set; }

        /// <summary>
        /// Gets or sets the number of FIRE-type Poms.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("FIRE")]
        public int Fire { get; set; }

        /// <summary>
        /// Gets or sets the number of PLANT-type Poms.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("PLANT")]
        public int Plant { get; set; }
    }
}
