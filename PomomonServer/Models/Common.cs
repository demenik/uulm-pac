using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    public class Tile
    {
        [JsonPropertyName("x")]
        public int X { get; set; }

        [JsonPropertyName("y")]
        public int Y { get; set; }

        [JsonPropertyName("terrain")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TerrainType Terrain { get; set; }

        [JsonPropertyName("type")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TileType Type { get; set; }
    }

    public class Coordinate
    {
        [JsonPropertyName("x")]
        public int X { get; set; }

        [JsonPropertyName("y")]
        public int Y { get; set; }
    }

    public enum TerrainType
    {
        SAVANNA,
        GLACIER,
        FOREST,
        CANYON,
        VOLCANICSOIL,
        SWAMP,
    }

    public enum TileType
    {
        NORMAL,
        STARTFIELD,
        ARENA,
        BERRYFARM,
    }

    public enum PomType
    {
        WATER,
        PLANT,
        FIRE,
    }
}
