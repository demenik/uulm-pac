using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a GAMESTATE message.
    /// Used to reconstruct or synchronize the complete session state.
    /// </summary>
    public class GameStateData
    {
        /// <summary>
        /// Gets or sets the list of players and their current resource counts.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("players")]
        public required List<GameStatePlayer> Players { get; set; }

        /// <summary>
        /// Gets or sets the list of all Poms currently present in the game.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("poms")]
        public required List<Pom> Poms { get; set; }

        /// <summary>
        /// Gets or sets the list of all non-water territories and their current owners.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("territory")]
        public required List<Territory> Territory { get; set; }
    }

    /// <summary>
    /// Represents gameplay-relevant information for a player within a GAMESTATE message.
    /// </summary>
    public class GameStatePlayer
    {
        /// <summary>
        /// Gets or sets the unique identifier of the player.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("playerId")]
        public required Guid PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the current amount of berries owned by the player.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("berries")]
        public required int Berries { get; set; }
    }
}
