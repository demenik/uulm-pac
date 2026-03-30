using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the overall board configuration containing all tiles and water routes.
    /// </summary>
    public class BoardConfig
    {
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
    }
}






public class BoardConfig
{
    public List<StartingArea> StartingAreas { get; set; } = new();
}

public class StartingArea
{
    public string Name { get; set; } = string.Empty;
}
