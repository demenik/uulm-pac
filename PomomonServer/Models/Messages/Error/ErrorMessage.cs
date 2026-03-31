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
        [JsonPropertyName("reason")]
        public required string Reason { get; set; }

        /// <summary>
        /// Gets or sets the machine-readable error code for systematic handling by the client.
        /// </summary>
        [JsonPropertyName("code")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required ErrorCode Code { get; set; }
    }

    /// <summary>
    /// Defines machine-readable error codes for specific failure scenarios.
    /// </summary>
    public enum ErrorCode
    {
        /// <summary> The requested move involves non-adjacent tiles. </summary>
        INVALID_MOVE_NON_ADJACENT,

        /// <summary> The chosen username is already taken. </summary>
        NAME_ALREADY_TAKEN,

        /// <summary> The target session does not exist. </summary>
        SESSION_NOT_FOUND,

        /// <summary> The session is already full. </summary>
        SESSION_FULL,

        /// <summary> The character is already selected by another player. </summary>
        CHARACTER_ALREADY_TAKEN,
    }
}
