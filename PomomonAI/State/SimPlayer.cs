namespace PomomonAI.State;

/// <summary> Lightweight struct tracking a player's berry counts. </summary>
public struct SimPlayer
{
    /// <summary> Player identifier. </summary>
    public short PlayerId;

    /// <summary> Total berries owned. Budget cap for placement. </summary>
    public int OwnedBerries;

    /// <summary> Berries spent this phase. </summary>
    public int SpentBerries;

    /// <summary> Berries gained this phase. </summary>
    public int GainedBerries;

    /// <summary> True if the player is disqualified or has given up. </summary>
    public bool IsDisqualified;

    /// <summary> True if the player has passed/finished their actions for the current phase. </summary>
    public bool PassedThisPhase;

    /// <summary> True if OwnedBerries >= cost. </summary>
    /// <param name="cost">Amount of berries to check against.</param>
    public readonly bool CanAfford(int cost) => OwnedBerries >= cost;
}
