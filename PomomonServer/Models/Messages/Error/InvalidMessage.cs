using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for an INVALID_MESSAGE.
    /// Sent by the server when a client transmits a message that does not conform to the protocol syntax.
    /// </summary>
    public class InvalidMessageData
    {
        /// <summary>
        /// Gets or sets the original faulty message string sent by the client.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("invalidMessage")]
        public required string InvalidMessage { get; set; }
    }
}
