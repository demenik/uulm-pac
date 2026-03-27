using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    public class BoardConfig
    {
        [JsonPropertyName("tiles")]
        public List<Tile> Tiles { get; set; } = new List<Tile>();

        [JsonPropertyName("waterRoutes")]
        public List<List<Coordinate>> WaterRoutes { get; set; } = new List<List<Coordinate>>();
    }
}
