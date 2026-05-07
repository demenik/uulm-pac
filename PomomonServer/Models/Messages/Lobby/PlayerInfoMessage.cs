using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a PLAYER_INFO message, summarizing the current session state.
    /// </summary>
    public class PlayerInfoData
    {
        /// <summary>
        /// Gets or sets the start time of the current timer in milliseconds (Unix timestamp).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("timerStart")]
        public long TimerStart { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("sessionId")]
        public required Guid SessionId { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of players allowed in the session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("maxPlayers")]
        public int MaxPlayers { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated chat room.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("roomId")]
        public required Guid RoomId { get; set; }

        /// <summary>
        /// Gets or sets the URL of the chat server.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("chatURL")]
        public required string ChatUrl { get; set; }

        /// <summary>
        /// Gets or sets the list of active participants (Players and AIs).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("players")]
        public required List<PlayerEntry> Players { get; set; }

        /// <summary>
        /// Gets or sets the list of names of passive observers (Spectators).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("spectators")]
        public required List<string> Spectators { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game is currently running.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("gameRunning")]
        public bool GameRunning { get; set; }
    }

    /// <summary>
    /// Represents an active participant (Player or AI) within a game session.
    /// </summary>
    public class PlayerEntry
    {
        /// <summary>
        /// Gets or sets the unique identifier for the player within this session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("playerId")]
        public required Guid PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the player.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        /// <summary>
        /// Gets or sets the role of the participant (PLAYER or AI).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("role")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required PlayerRole Role { get; set; }

        /// <summary>
        /// Gets or sets the character selected by the player.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("character")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required CharacterType Character { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player is ready to start the game.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("ready")]
        public bool Ready { get; set; }
    }
}
