using PomomonShared.Models;
namespace PomomonAI.Core.Data;

/// <summary>
/// Represents the current state of the game as known to the client.
/// </summary>
public class AIPlayerState // TODO: maybe include AIs player state into whole board state or safe through a more optimal way (smth with GameState message)?
{
    /// <summary> Gets or sets Berries owned by the AI. </summary>
    public int OwnedBerries { get; set; } = 0;

    /// <summary> Gets or sets Berries owned by the AI. </summary>
    public int SpentBerries { get; set; } = 0;

    /// <summary> Gets or sets Berries owned by the AI. </summary>
    public int GainedBerries { get; set; } = 0;

    /// <summary>  </summary>
    public Dictionary<Guid, Pom> OwnedPoms { get; set; } = new();

    /// <summary> Resets PlayerStates of the AI</summary>
    public void Reset()
    {
        OwnedBerries = 0;
        OwnedPoms.Clear();
    }

    /// <summary> Checks whether an amount of berries can be spent. </summary>
    public bool CanAfford(int cost) => OwnedBerries >= cost;
}
