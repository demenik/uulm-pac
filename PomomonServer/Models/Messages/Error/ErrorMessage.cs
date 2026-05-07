using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for an ERROR message.
    /// Sent by the server in response to invalid client actions or requests.
    /// </summary>
    public class ErrorData
    {
        /// <summary>
        /// Gets or sets a human-readable explanation of why the error occurred.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("reason")]
        public required string Reason { get; set; }

        /// <summary>
        /// Gets or sets the machine-readable error code for systematic handling by the client.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("code")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required ErrorCode Code { get; set; }
    }
}
