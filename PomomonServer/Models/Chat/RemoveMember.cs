using System.Text.Json.Serialization;

namespace PomomonServer.Models;

/// <summary>
/// Represents a request to remove a member from a chatroom.
/// Parameters are typically provided in the URL path.
/// </summary>
public class RemoveMemberRequest
{
    /// <summary>
    /// Gets or sets the unique identifier of the chatroom.
    /// </summary>
    [JsonPropertyName("id")]
    public required Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the user to remove.
    /// </summary>
    [JsonPropertyName("user_id")]
    public required Guid UserId { get; set; }
}

/// <summary>
/// Represents the response for removing a member from a chatroom.
/// </summary>
public class RemoveMemberResponse
{
    /// <summary>
    /// Gets or sets the success or info message.
    /// </summary>
    [JsonPropertyName("message")]
    public required string Message { get; set; }
}
