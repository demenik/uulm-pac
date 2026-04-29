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
        public static BoardConfig Default
        {
            get
            {
                var config = new BoardConfig
                {
                    Tiles = new List<Tile>
                    {
                        new Tile
                        {
                            X = 0,
                            Y = 0,
                            Type = TileType.STARTFIELD,
                            Terrain = TerrainType.SAVANNA,
                        },
                        new Tile
                        {
                            X = 1,
                            Y = 0,
                            Type = TileType.STARTFIELD,
                            Terrain = TerrainType.FOREST,
                        },
                        new Tile
                        {
                            X = 0,
                            Y = 1,
                            Type = TileType.ARENA,
                            Terrain = TerrainType.GLACIER,
                        },
                        new Tile
                        {
                            X = 1,
                            Y = 1,
                            Type = TileType.BERRYFARM,
                            Terrain = TerrainType.CANYON,
                        },
                        new Tile()
                        {
                            X = 2,
                            Y = 0,
                            Type = TileType.NORMAL,
                            Terrain = TerrainType.SWAMP,
                        },
                        new Tile()
                        {
                            X = 2,
                            Y = 1,
                            Type = TileType.NORMAL,
                            Terrain = TerrainType.SWAMP,
                        },
                        new Tile()
                        {
                            X = 2,
                            Y = 2,
                            Type = TileType.NORMAL,
                            Terrain = TerrainType.SAVANNA,
                        }
                    },
                    WaterRoutes = new List<List<Coordinate>>(),
                };

                foreach (var tile in config.Tiles)
                {
                    config.TileMap[(tile.X, tile.Y)] = tile;
                }

                return config;
            }
        }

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

        // ================
        // Non-JSON helpers
        // ================

        /// <summary> Dictionary of all tiles indexed by their (x, y) coordinates. </summary>
        [JsonIgnore]
        public Dictionary<(int x, int y), Tile> TileMap { get; set; } = new();

        /// <summary> Adjacency list representing the connections between tiles (land and water). </summary>
        [JsonIgnore]
        public Dictionary<(int x, int y), List<(int x, int y)>> GraphEdges { get; set; } = new();

        /// <summary>
        /// Gets the maximum number of players allowed on this board,
        /// determined by the total number of configured start fields.
        /// </summary>
        [JsonIgnore]
        public int MaxPlayers => Tiles.Count(tile => tile.Type == TileType.STARTFIELD);
    }
}
