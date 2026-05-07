using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a RECONNECT message.
    /// Used by clients to resume their state in a session after a connection loss.
    /// </summary>
    public class ReconnectData
    {
        /// <summary>
        /// Gets or sets the unique player identifier previously assigned by the server.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("playerId")]
        public required Guid PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the session the client wants to rejoin.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("sessionId")]
        public required Guid SessionId { get; set; }

        /// <summary>
        /// Gets or sets the secret token provided during the initial connection to authorize the reconnection.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("reconnectToken")]
        public required Guid ReconnectToken { get; set; }
    }
}
