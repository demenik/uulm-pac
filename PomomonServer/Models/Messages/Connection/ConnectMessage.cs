using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a CONNECT message, used by clients to join a game session.
    /// </summary>
    public class ConnectData
    {
        /// <summary>
        /// Gets or sets the display name the client intends to use within the session.
        /// </summary>
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        /// <summary>
        /// Gets or sets the desired role for the client (e.g., PLAYER, AI, or SPECTATOR).
        /// </summary>
        [JsonPropertyName("role")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required PlayerRole Role { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier (UUID v4) of the target session.
        /// </summary>
        [JsonPropertyName("sessionId")]
        public required Guid SessionId { get; set; }
    }
}
