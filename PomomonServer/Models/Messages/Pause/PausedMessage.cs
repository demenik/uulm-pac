using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a PAUSED message.
    /// Broadcast by the server to inform all clients about a change in the game's pause state.
    /// </summary>
    public class PausedData
    {
        /// <summary>
        /// Gets or sets the Unix timestamp (in milliseconds) indicating when the pause started
        /// (if <see cref="Paused"/> is true) or when the phase timer resumed (if false).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("timerStart")]
        public long TimerStart { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game is currently paused (true) or has resumed (false).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("paused")]
        public bool Paused { get; set; }
    }
}
