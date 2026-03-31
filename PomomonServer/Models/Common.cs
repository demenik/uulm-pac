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
    public enum TerrainType
    {
        /// <summary>
        /// Savanna terrain.
        /// </summary>
        SAVANNA,

        /// <summary>
        /// Glacier terrain.
        /// </summary>
        GLACIER,

        /// <summary>
        /// Forest terrain.
        /// </summary>
        FOREST,

        /// <summary>
        /// Canyon terrain.
        /// </summary>
        CANYON,

        /// <summary>
        /// Volcanic soil terrain.
        /// </summary>
        VOLCANICSOIL,

        /// <summary>
        /// Swamp terrain.
        /// </summary>
        SWAMP,
    }

    /// <summary>
    /// Defines the functional roles a tile can take in the game.
    /// </summary>
    public enum TileType
    {
        /// <summary>
        /// A normal tile with no special function.
        /// </summary>
        NORMAL,

        /// <summary>
        /// A starting tile where players begin.
        /// </summary>
        STARTFIELD,

        /// <summary>
        /// An arena tile for battles.
        /// </summary>
        ARENA,

        /// <summary>
        /// A berry farm tile for gathering resources.
        /// </summary>
        BERRYFARM,
    }

    /// <summary>
    /// Defines the element types a Pom can be.
    /// </summary>
    public enum PomType
    {
        /// <summary>
        /// Water Pomomon Type.
        /// </summary>
        WATER,

        /// <summary>
        /// Plant Pomomon Type.
        /// </summary>
        PLANT,

        /// <summary>
        /// Fire Pomomon Type.
        /// </summary>
        FIRE,
    }

    /// <summary>
    /// Represents a single Pomomon entity with its identity, ownership, and grid position.
    /// </summary>
    public class Pom
    {
        /// <summary>
        /// Gets or sets the unique identifier for this Pomomon. Assigned by the server.
        /// </summary>
        [JsonPropertyName("pomId")]
        public required Guid PomId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the player who currently owns this Pom.
        /// </summary>
        [JsonPropertyName("ownerId")]
        public required Guid OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the elemental type of the Pom (e.g., FIRE, WATER, PLANT).
        /// </summary>
        [JsonPropertyName("type")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required PomType Type { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate of the Pom on the board.
        /// </summary>
        [JsonPropertyName("x")]
        public int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the Pom on the board.
        /// </summary>
        [JsonPropertyName("y")]
        public int Y { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Pom was fed during the supply phase.
        /// </summary>
        [JsonPropertyName("fed")]
        public bool Fed { get; set; }
    }
}
