using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary>
/// Zero-allocation game snapshot using only value types and pre-allocated arrays.
/// Serves as the source of truth inside the AI during search.
/// </summary>
public struct SimGameState
{
    /// <summary> AI player's berry state. </summary>
    public SimPlayer Player;

    /// <summary> Pre-allocated array of enemy berry states. Sized by caller after receiving config. </summary>
    public SimPlayer[] Enemies;

    /// <summary> Pre-allocated array of all Poms on the board. Sized by caller after receiving config. </summary>
    public SimPom[] Poms;

    /// <summary> Number of valid entries in Enemies. </summary>
    public int EnemyCount;

    /// <summary> Number of valid entries in Poms. </summary>
    public int PomCount;

    /// <summary> Current game phase. </summary>
    public PhaseType CurrentPhase;

    /// <summary>
    /// Creates a new state with externally pre-allocated arrays.
    /// Caller must size the arrays based on MatchConfig and BoardConfig received from the server.
    /// </summary>
    /// <param name="enemies">Pre-allocated array for enemy berry states (max capacity).</param>
    /// <param name="poms">Pre-allocated array for all Poms (max capacity).</param>
    public SimGameState(SimPlayer[] enemies, SimPom[] poms)
    {
        Enemies = enemies;
        Poms = poms;
        EnemyCount = 0;
        PomCount = 0;
        CurrentPhase = PhaseType.SUPPLY_PHASE;
        Player = default;
    }

    /// <summary> Fast-clones this state into a pre-allocated target (no heap alloc). </summary>
    /// <param name="target">Pre-allocated SimGameState to receive the copy (must have arrays at least as large).</param>
    public readonly void DeepCloneTo(ref SimGameState target)
    {
        target.Player = Player;
        target.EnemyCount = EnemyCount;
        target.PomCount = PomCount;
        target.CurrentPhase = CurrentPhase;
        if (target.Enemies.Length >= EnemyCount)
            Array.Copy(Enemies, target.Enemies, EnemyCount);
        if (target.Poms.Length >= PomCount)
            Array.Copy(Poms, target.Poms, PomCount);
    }

    /// <summary> Applies a SUPPLY_UPDATE message to update this state. </summary>
    /// <param name="supply">The supply update data from the server.</param>
    /// <param name="playerId">The AI's own player ID to identify its berry info.</param>
    public void ApplySupplyUpdate(SupplyUpdateData supply, Guid playerId)
    {
        EnemyCount = 0;
        PomCount = 0;

        foreach (var b in supply.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player = new SimPlayer
                {
                    PlayerId = b.PlayerId,
                    OwnedBerries = b.Total,
                    SpentBerries = b.Spent,
                    GainedBerries = b.Gained,
                };
            }
            else
            {
                if (EnemyCount >= Enemies.Length)
                    continue;

                Enemies[EnemyCount++] = new SimPlayer
                {
                    PlayerId = b.PlayerId,
                    OwnedBerries = b.Total,
                    SpentBerries = b.Spent,
                    GainedBerries = b.Gained,
                };
            }
        }

        foreach (var p in supply.Poms)
        {
            if (PomCount >= Poms.Length)
                break;

            Poms[PomCount++] = SimPom.FromPom(p);
        }
    }
}
