using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a PHASE_START message.
    /// Broadcast by the server to inform clients of the next phase and its time constraints.
    /// </summary>
    public class PhaseStartData
    {
        /// <summary>
        /// Gets or sets the current phase the session is entering.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("phase")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required PhaseType Phase { get; set; }

        /// <summary>
        /// Gets or sets the Unix timestamp (in milliseconds) after which the server will no longer accept client actions.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("actionEnd")]
        public required long ActionEnd { get; set; }

        /// <summary>
        /// Gets or sets the Unix timestamp (in milliseconds) indicating when the entire phase concludes.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("phaseEnd")]
        public required long PhaseEnd { get; set; }

        /// <summary>
        /// Gets or sets the current round number (starting from 1).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("round")]
        public required int Round { get; set; }
    }
}
