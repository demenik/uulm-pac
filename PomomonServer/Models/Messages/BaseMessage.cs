using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// The base container for all network messages, providing a common structure with a type and a payload.
    /// </summary>
    /// <typeparam name="T">The type of the data payload contained in the message.</typeparam>
    public class BaseMessage<T>
    {
        /// <summary>
        /// Gets or sets the type of the message, which determines how the data part should be interpreted.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("messageType")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required MessageType Type { get; set; }

        /// <summary>
        /// Gets or sets the specific data payload of the message.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("data")]
        public required T Data { get; set; }
    }
}
