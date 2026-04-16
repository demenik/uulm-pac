using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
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
                Converters = { new JsonStringEnumConverter() },
            };

            var schemaMap = new Dictionary<Type, string>
            {
                { typeof(BoardConfig), "board.schema.json" },
                { typeof(MatchConfig), "game.schema.json" },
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

            GenerateProtocolSchema(configDir, options);
        }

        private static void GenerateProtocolSchema(string configDir, JsonSerializerOptions options)
        {
            var payloadTypes = typeof(MessageType)
                .Assembly.GetTypes()
                .Where(t =>
                    t.IsClass && t.Namespace == "PomomonServer.Models" && t.Name.EndsWith("Data")
                )
                .OrderBy(t => t.Name)
                .ToList();

            var oneOfArray = new JsonArray();
            var unmappedTypes = new List<string>();

            foreach (var payloadType in payloadTypes)
            {
                try
                {
                    // Use reflection to call UncheckedToMessage<T> to get the correct MessageType mapping
                    var instance =
                        System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
                            payloadType
                        );
                    var method = typeof(MessageExtensions)
                        .GetMethod("UncheckedToMessage")
                        ?.MakeGenericMethod(payloadType);
                    var message = method?.Invoke(null, [instance]);

                    if (message == null)
                        continue;

                    var typeProp = message.GetType().GetProperty("Type");
                    var messageTypeValue = typeProp?.GetValue(message)?.ToString();

                    if (string.IsNullOrEmpty(messageTypeValue))
                        continue;

                    // Generate schema for this specific message specialization
                    var messageGenericType = typeof(BaseMessage<>).MakeGenericType(payloadType);
                    var messageSchema = options.GetJsonSchemaAsNode(messageGenericType);

                    if (messageSchema is JsonObject schemaObj)
                    {
                        // Clean up the inner schema
                        schemaObj.Remove("$schema");

                        // Constrain 'messageType' to the specific value for this payload
                        if (
                            schemaObj.TryGetPropertyValue("properties", out var props)
                            && props is JsonObject propsObj
                        )
                        {
                            propsObj["messageType"] = new JsonObject
                            {
                                ["const"] = messageTypeValue,
                            };
                        }

                        oneOfArray.Add(schemaObj);
                    }
                }
                catch
                {
                    unmappedTypes.Add(payloadType.Name);
                }
            }

            var protocolSchema = new JsonObject
            {
                ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
                ["title"] = "Pomomon Message",
                ["description"] = "Message schema of the Pomomon Arena Champions protocol.",
                ["oneOf"] = oneOfArray,
            };

            var filePath = Path.Combine(configDir, "message.schema.json");
            File.WriteAllText(filePath, protocolSchema.ToString());
            Console.WriteLine("[Build-Step] Generated message.schema.json");

            if (unmappedTypes.Count > 0)
            {
                Console.WriteLine(
                    $"[Build-Step] Warning: Could not map these types to message schema: {string.Join(", ", unmappedTypes)}"
                );
            }
        }
    }
}
