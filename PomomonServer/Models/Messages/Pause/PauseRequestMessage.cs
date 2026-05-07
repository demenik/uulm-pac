using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a PAUSE_REQUEST message.
    /// Sent by human clients to request a state change in the game's pause status.
    /// </summary>
    public class PauseRequestData
    {
        /// <summary>
        /// Gets or sets a value indicating whether the game should be paused (true) or resumed (false).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("pause")]
        public bool Pause { get; set; }
    }
}
