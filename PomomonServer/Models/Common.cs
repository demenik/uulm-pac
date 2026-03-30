using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents a single field on the game board with specific coordinates, terrain, and type.
    /// </summary>
    public class Tile
    {
        /// <summary>
        /// Gets or sets the X-coordinate of the tile.
        /// </summary>
        [JsonPropertyName("x")]
        public required int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the tile.
        /// </summary>
        [JsonPropertyName("y")]
        public required int Y { get; set; }

        /// <summary>
        /// Gets or sets the terrain category of the tile.
        /// </summary>
        [JsonPropertyName("terrain")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required TerrainType Terrain { get; set; }

        /// <summary>
        /// Gets or sets the functional type of the tile (e.g., Arena, Farm).
        /// </summary>
        [JsonPropertyName("type")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required TileType Type { get; set; }
    }

    /// <summary>
    /// Simple coordinate pair representing a position on the grid.
    /// </summary>
    public class Coordinate
    {
        /// <summary>
        /// Gets or sets the X-position.
        /// </summary>
        [JsonPropertyName("x")]
        public required int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-position.
        /// </summary>
        [JsonPropertyName("y")]
        public required int Y { get; set; }
    }

    /// <summary>
    /// Defines the possible terrain categories for tiles.
    /// </summary>
#pragma warning disable CS1591
    public enum TerrainType
    {
        SAVANNA,
        GLACIER,
        FOREST,
        CANYON,
        VOLCANICSOIL,
        SWAMP,
    }
#pragma warning restore CS1591

    /// <summary>
    /// Defines the functional roles a tile can take in the game.
    /// </summary>
#pragma warning disable CS1591
    public enum TileType
    {
        NORMAL,
        STARTFIELD,
        ARENA,
        BERRYFARM,
    }
#pragma warning restore CS1591

    /// <summary>
    /// Defines the element types a Pom can be.
    /// </summary>
#pragma warning disable CS1591
    public enum PomType
    {
        WATER,
        PLANT,
        FIRE,
    }
#pragma warning restore CS1591
}
