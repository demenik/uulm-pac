using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the data payload for a VICTORY message.
    /// Provides the final results and historical statistics of the session.
    /// </summary>
    public class VictoryData
    {
        /// <summary>
        /// Gets or sets the ID of the winning player (Champion).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("pomomonArenaChampion")]
        public required Guid PomomonArenaChampion { get; set; }

        /// <summary>
        /// Gets or sets the condition that triggered the game end.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("winReason")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required WinReason WinReason { get; set; }

        /// <summary>
        /// Gets or sets the total cumulative statistics for every player.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("playerStats")]
        public required List<PlayerStats> PlayerStats { get; set; }

        /// <summary>
        /// Gets or sets a dictionary where the key is the round index (as string)
        /// and the value is a map of player IDs to their specific round stats.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("roundStats")]
        public required Dictionary<
            string,
            Dictionary<Guid, RoundPlayerSnapshot>
        > RoundStats
        { get; set; }
    }

    /// <summary>
    /// Defines the reasons why a game session ended and a winner was declared.
    /// </summary>
    public enum WinReason
    {
        /// <summary> A player controlled all available arenas on the board. </summary>
        ALL_ARENAS_CONTROLLED,

        /// <summary> Only one player has Poms remaining. </summary>
        ONLY_PLAYER_WITH_POMS,

        /// <summary> Max rounds reached: Player controlled the most arenas. </summary>
        MOST_ARENAS_CONTROLLED,

        /// <summary> Max rounds reached: Player controlled the most territory tiles. </summary>
        MOST_TERRITORY_CONTROLLED,

        /// <summary> Max rounds reached: Player owned the most Poms. </summary>
        MOST_POMS_OWNED,

        /// <summary> Max rounds reached: Player owned the most berries. </summary>
        MOST_BERRIES_OWNED,

        /// <summary> Max rounds reached: Tie-breaker was decided by a random algorithm. </summary>
        RANDOM_ALGO,
    }

    /// <summary>
    /// Represents cumulative statistics for a player throughout the entire match.
    /// </summary>
    public class PlayerStats
    {
#pragma warning disable CS1591
        [JsonRequired]
        [JsonPropertyName("playerId")]
        public required Guid PlayerId { get; set; }

        [JsonRequired]
        [JsonPropertyName("boughtPoms")]
        public int BoughtPoms { get; set; } // TODO: tracking when buying pom

        [JsonRequired]
        [JsonPropertyName("lostPoms")]
        public int LostPoms { get; set; }

        [JsonRequired]
        [JsonPropertyName("fledPoms")]
        public int FledPoms { get; set; }

        [JsonRequired]
        [JsonPropertyName("gainedTiles")]
        public int GainedTiles { get; set; }

        [JsonRequired]
        [JsonPropertyName("lostTiles")]
        public int LostTiles { get; set; }

        [JsonRequired]
        [JsonPropertyName("gainedBerries")]
        public int GainedBerries { get; set; }

        [JsonRequired]
        [JsonPropertyName("soldBerries")]
        public int SoldBerries { get; set; }

        [JsonRequired]
        [JsonPropertyName("wonFights")]
        public int WonFights { get; set; }

        [JsonRequired]
        [JsonPropertyName("lostFights")]
        public int LostFights { get; set; }

        [JsonRequired]
        [JsonPropertyName("mostUsedPomType")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PomType MostUsedPomType { get; set; } // TODO: tracking when placing pom

        [JsonRequired]
        [JsonPropertyName("swimAmount")]
        public int SwimAmount { get; set; }
#pragma warning restore CS1591
    }

    /// <summary>
    /// Represents a snapshot of a player's standing at the end of a specific round.
    /// </summary>
    public class RoundPlayerSnapshot
    {
#pragma warning disable CS1591
        [JsonRequired]
        [JsonPropertyName("territoryCount")]
        public int TerritoryCount { get; set; }

        [JsonRequired]
        [JsonPropertyName("pomCount")]
        public int PomCount { get; set; }

        [JsonRequired]
        [JsonPropertyName("berryCount")]
        public int BerryCount { get; set; }

        [JsonRequired]
        [JsonPropertyName("wonFights")]
        public int WonFights { get; set; }

        [JsonRequired]
        [JsonPropertyName("arenaCount")]
        public int ArenaCount { get; set; }

        [JsonRequired]
        [JsonPropertyName("berryFarmCount")]
        public int BerryFarmCount { get; set; }
#pragma warning restore CS1591
    }
}
