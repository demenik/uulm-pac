using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a PLACE_UPDATE message.
    /// Broadcast by the server during the placement phase to show new units and updated resource counts.
    /// </summary>
    public class PlaceUpdateData
    {
        /// <summary>
        /// Gets or sets the list of newly added Poms that were placed on the board during this phase.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("poms")]
        public required List<Pom> Poms { get; set; }

        /// <summary>
        /// Gets or sets the list of berry resource information for each player, reflecting spending in this phase.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("berriesAmount")]
        public required List<BerryInfo> BerriesAmount { get; set; }
    }
}
