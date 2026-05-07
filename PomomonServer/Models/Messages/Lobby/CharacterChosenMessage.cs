using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a CHARACTER_CHOSEN message.
    /// Sent by the client to pick a specific trainer avatar or deselect their current choice.
    /// </summary>
    public class CharacterChosenData
    {
        /// <summary>
        /// Gets or sets the character selected by the client.
        /// Use <see cref="CharacterType.NONE"/> to deselect the current character.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("character")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required CharacterType Character { get; set; }
    }
}
