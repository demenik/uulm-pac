using System.Text.Json.Serialization;

namespace PomomonServer.Models;

/// <summary> Error response payload from the chat server. </summary>
public class ChatServerError
{
    /// <summary> Error Message </summary>
    [JsonPropertyName("message")]
    public required String Message { get; set; }
}
