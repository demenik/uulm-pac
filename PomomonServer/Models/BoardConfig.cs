using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the overall board configuration containing all tiles and water routes.
    /// </summary>
    public class BoardConfig
    {
        /// <summary>
        /// Provides a basic, valid default board configuration.
        /// Useful as a fallback to prevent NullReferenceExceptions during session initialization.
        /// </summary>
        [JsonIgnore]
        public static BoardConfig Default =>
            new BoardConfig
            {
                Tiles = new List<Tile>(),
                WaterRoutes = new List<List<Coordinate>>(),
            };

        /// <summary>
        /// Gets or sets the list of all land tiles on the map.
        /// </summary>
        [JsonPropertyName("tiles")]
        public required List<Tile> Tiles { get; set; } = new List<Tile>();

        /// <summary>
        /// Gets or sets the list of water routes, where each route is a list of coordinates
        /// connecting two land tiles.
        /// </summary>
        [JsonPropertyName("waterRoutes")]
        public required List<List<Coordinate>> WaterRoutes { get; set; } =
            new List<List<Coordinate>>();

        /// <summary>
        /// Gets the maximum number of players allowed on this board,
        /// determined by the total number of configured start fields.
        /// </summary>
        [JsonIgnore]
        public int MaxPlayers => Tiles.Count(tile => tile.Type == TileType.STARTFIELD);
    }
}
