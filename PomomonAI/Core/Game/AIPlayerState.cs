using PomomonShared.Models;
namespace PomomonAI.Core.Game;

/// <summary>
/// Represents the current state of the game as known to the client.
/// </summary>
public class AIPlayerState // TODO: maybe include AIs player state into whole board state or safe through a more optimal way?
{
    /// <summary> Gets or sets Berries owned by the AI. </summary>
    public int OwnedBerries { get; set; } = 0;

}
