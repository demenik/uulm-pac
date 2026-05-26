using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PomomonShared.Models;

/// <summary>
/// Represents a request to create a new chatroom.
/// </summary>
public class CreateChatroomRequest
{
    /// <summary>
    /// Gets or sets the chatroom name. (Required, 1-50 chars)
    /// </summary>
    [JsonPropertyName("name")]
    [JsonRequired]
    [MinLength(1)]
    [MaxLength(50)]
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets whether bots can be added to this chatroom.
    /// </summary>
    [JsonPropertyName("bots_allowed")]
    public bool BotsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the optional description of the chatroom. (Max 200 chars)
    /// </summary>
    [JsonPropertyName("description")]
    [MaxLength(200)]
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets whether the room is public (anyone can join).
    /// </summary>
    [JsonPropertyName("is_townsquare")]
    public bool IsPublic { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the room is unlisted from the public list.
    /// </summary>
    [JsonPropertyName("unlisted")]
    public bool IsUnlisted { get; set; } = false;
}

/// <summary>
/// Represents the response data after creating a chatroom.
/// Includes full chatroom details.
/// </summary>
public class CreateChatroomResponse
{
    /// <summary> Gets or sets the unique chatroom identifier. </summary>
    [JsonPropertyName("id")]
    public required Guid Id { get; set; }

    /// <summary> Gets or sets the chatroom name. </summary>
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /// <summary> Gets or sets the chatroom description. </summary>
    [JsonPropertyName("description")]
    public object? Description { get; set; }

    /// <summary> Gets or sets the URL to the chatroom image. </summary>
    [JsonPropertyName("image")]
    public required string Image { get; set; }

    /// <summary> Gets or sets whether the room is unlisted from the public list. </summary>
    [JsonPropertyName("unlisted")]
    public required bool Unlisted { get; set; }

    /// <summary> Gets or sets whether the room is pinned to the top for all users. </summary>
    [JsonPropertyName("pinned")]
    public required bool Pinned { get; set; }

    /// <summary> Gets or sets whether this chatroom is soft-deleted. </summary>
    [JsonPropertyName("deleted")]
    public required bool Deleted { get; set; }

    /// <summary> Gets or sets whether the room is a public townsquare. </summary>
    [JsonPropertyName("is_townsquare")]
    public required bool IsTownsquare { get; set; }

    /// <summary> Gets or sets whether bots can be added to this chatroom. </summary>
    [JsonPropertyName("bots_allowed")]
    public required bool BotsAllowed { get; set; }

    /// <summary> Gets or sets the ISO 8601 creation timestamp. </summary>
    [JsonPropertyName("created_at")]
    public required string CreatedAt { get; set; }

    /// <summary> Gets or sets the ISO 8601 timestamp of last activity. </summary>
    [JsonPropertyName("last_activity")]
    public object? LastActivity { get; set; }

    /// <summary> Gets or sets whether the current user has favorited this room. </summary>
    [JsonPropertyName("is_favorited")]
    public bool? IsFavorited { get; set; }

    /// <summary> Gets or sets whether the current user has notifications enabled. </summary>
    [JsonPropertyName("is_unmuted")]
    public bool? IsUnmuted { get; set; }

    /// <summary> Gets or sets the current user's role in this room. </summary>
    [JsonPropertyName("user_role")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ChatroomRole? UserRole { get; set; }

    /// <summary> Gets or sets whether the current user can manage members and edit the room. </summary>
    [JsonPropertyName("can_manage")]
    public bool? CanManage { get; set; }

    /// <summary> Gets or sets the token for invite links (visible only to managers). </summary>
    [JsonPropertyName("join_token")]
    public Guid? JoinToken { get; set; }
}

/// <summary>
/// Defines the roles a user can have within a chatroom.
/// </summary>
public enum ChatroomRole
{
    /// <summary> Regular member with standard permissions. </summary>
    MEMBER,

    /// <summary> Manager with administrative permissions for the chatroom. </summary>
    MANAGE,
}
