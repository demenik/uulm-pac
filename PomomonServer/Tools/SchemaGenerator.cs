using System.Text.Json;
using System.Text.Json.Schema;
using PomomonServer.Models;

namespace PomomonServer.Tools
{
    /// <summary> Tool class to generate JSON schemas. </summary>
    public static class SchemaGenerator
    {
        /// <summary> Generates all JSON schemas. </summary>
        public static void GenerateAll()
        {
            var options = new JsonSerializerOptions(JsonSerializerOptions.Web)
            {
                WriteIndented = true,
            };

            var schemaMap = new Dictionary<Type, string>
            {
                { typeof(BoardConfig), "board.schema.json" },
                { typeof(MatchConfig), "match.schema.json" },
            };

            var configDir = Path.Combine(Directory.GetCurrentDirectory(), "..", "config");
            Directory.CreateDirectory(configDir);

            foreach (var entry in schemaMap)
            {
                var schema = options.GetJsonSchemaAsNode(entry.Key);
                var filePath = Path.Combine(configDir, entry.Value);

                File.WriteAllText(filePath, schema.ToString());
                Console.WriteLine($"[Build-Step] Generated {entry.Value}");
            }
        }
    }
}
