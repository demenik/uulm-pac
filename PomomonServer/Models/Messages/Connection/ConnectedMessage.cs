using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a CONNECTED message, sent by the server to confirm
    /// a successful connection or reconnection to a session.
    /// </summary>
    public class ConnectedData
    {
        /// <summary>
        /// Gets or sets the unique token used by the client to reconnect to the session
        /// in case of a connection loss.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("reconnectToken")]
        public required Guid ReconnectToken { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier that identifies the client within the
        /// lobby and the game throughout the entire session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("playerId")]
        public required Guid PlayerId { get; set; }
    }
}
