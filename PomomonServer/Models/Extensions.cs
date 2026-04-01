using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary> Useful model-related extensions. </summary>
    public static class ModelExtensions
    {
        /// <summary>
        /// The default options used for all JSON operations.
        /// </summary>
        public static readonly JsonSerializerOptions DefaultOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // For \ escaption
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() },
#if DEBUG
            WriteIndented = true
#else
            WriteIndented = false
#endif
        };

        /// <summary>
        /// Serializes the specified object to a JSON string using the default game settings.
        /// </summary>
        public static string ToJson(this object obj)
        {
            return JsonSerializer.Serialize(obj, DefaultOptions);
        }

        /// <summary>
        /// Deserializes the JSON string to the specified type using the default game settings.
        /// </summary>
        public static T? FromJson<T>(this string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return default;
            return JsonSerializer.Deserialize<T>(json, DefaultOptions);
        }
    }
}
