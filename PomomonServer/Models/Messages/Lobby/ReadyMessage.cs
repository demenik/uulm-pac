using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a READY message.
    /// Sent by the client to toggle their readiness status in the lobby.
    /// </summary>
    public class ReadyData
    {
        /// <summary>
        /// Gets or sets a value indicating whether the client is ready to start the game.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("ready")]
        public bool Ready { get; set; }
    }
}
