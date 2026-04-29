using System.Text.Json.Serialization;

namespace PomomonServer.Models;

/// <summary>
/// Represents a request to delete a chatroom.
/// Parameters are typically provided in the URL path.
/// </summary>
public class DeleteChatroomRequest
{
    /// <summary>
    /// Gets or sets the unique identifier of the chatroom to delete.
    /// </summary>
    [JsonPropertyName("id")]
    [JsonRequired]
    public required Guid Id { get; set; }
}

/// <summary>
/// Represents the response for a chatroom deletion request.
/// </summary>
public class DeleteChatroomResponse
{
    /// <summary>
    /// Gets or sets the success or info message.
    /// </summary>
    [JsonPropertyName("message")]
    public required string Message { get; set; }
}
