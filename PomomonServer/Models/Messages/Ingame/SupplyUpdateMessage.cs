using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a SUPPLY_UPDATE message.
    /// Sent by the server to update clients on all Poms and player resources.
    /// </summary>
    public class SupplyUpdateData
    {
        /// <summary>
        /// Gets or sets the list of all Poms currently existing on the game board.
        /// </summary>
        [JsonPropertyName("poms")]
        public required List<Pom> Poms { get; set; }

        /// <summary>
        /// Gets or sets the list of berry resource information for each player.
        /// </summary>
        [JsonPropertyName("berriesAmount")]
        public required List<BerryInfo> BerriesAmount { get; set; }
    }

    /// <summary>
    /// Contains information about a player's berry resources in the current phase.
    /// </summary>
    public class BerryInfo
    {
        /// <summary>
        /// Gets or sets the unique identifier of the player.
        /// </summary>
        [JsonPropertyName("playerId")]
        public required Guid PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the amount of berries spent by the player during this phase.
        /// </summary>
        [JsonPropertyName("spent")]
        public required int Spent { get; set; }

        /// <summary>
        /// Gets or sets the amount of berries gained by the player during this phase.
        /// </summary>
        [JsonPropertyName("gained")]
        public required int Gained { get; set; }

        /// <summary>
        /// Gets or sets the total number of berries the player owns after phase calculations.
        /// </summary>
        [JsonPropertyName("total")]
        public required int Total { get; set; }
    }
}
