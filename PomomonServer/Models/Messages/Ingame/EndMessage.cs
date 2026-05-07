using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for an END_MESSAGE.
    /// Broadcast by the server to finalize the round's state.
    /// </summary>
    public class EndMessageData
    {
        /// <summary>
        /// Gets or sets the list of Poms being released (removed) because they were not fed.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("poms")]
        public required List<Pom> Poms { get; set; }

        /// <summary>
        /// Gets or sets the list of territories that have changed owners during this round.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("territory")]
        public required List<Territory> Territory { get; set; }

        /// <summary>
        /// Gets or sets the list of player IDs for players who have been eliminated this round.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("eliminatedPlayers")]
        public required List<Guid> EliminatedPlayers { get; set; }
    }
}
