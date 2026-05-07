using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a HELLO_CLIENT message, containing a list of available game sessions.
    /// </summary>
    public class HelloClientData
    {
        /// <summary>
        /// Gets or sets the list of available sessions on the server. Contains at least one session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("sessions")]
        public required List<SessionInfo> Sessions { get; set; }
    }

    /// <summary>
    /// Contains detailed information about a single game session.
    /// </summary>
    public class SessionInfo
    {
        /// <summary>
        /// Gets or sets the unique identifier of the session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("sessionId")]
        public required Guid SessionId { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of players (PLAYER or AI) allowed in the session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("maxPlayers")]
        public int MaxPlayers { get; set; }

        /// <summary>
        /// Gets or sets the number of players currently connected to the session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("connectedPlayers")]
        public int ConnectedPlayers { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game is currently running.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("gameRunning")]
        public bool GameRunning { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of messages a client can send per second before they are discarded.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("messageLimitPerSecond")]
        public int MessageLimitPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the match configuration used in this session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("gameConfig")]
        public required MatchConfig? GameConfig { get; set; }

        /// <summary>
        /// Gets or sets the board configuration used in this session.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("boardConfig")]
        public required BoardConfig? BoardConfig { get; set; }
    }
}
