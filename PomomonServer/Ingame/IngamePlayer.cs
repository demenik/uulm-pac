using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Represents a player within a running game, wrapping a <see cref="ConnectedClient"/>
/// and tracking their ingame-specific state.
/// </summary>
public class IngamePlayer
{
    /// <summary>
    /// Gets the underlying <see cref="ConnectedClient"/> for this player.
    /// </summary>
    public ConnectedClient Client { get; private set; }

    /// <summary>
    /// Gets or sets the current amount of berries this player possesses.
    /// </summary>
    public int Berries { get; set; }

    /// <summary>
    /// Gets or sets the number of fights this player has won in the current round used for Round-Snapshot.
    /// </summary>
    public int WonFightsThisRound { get; set; }

    /// <summary>
    /// Gets or sets the cumulative global statistics.
    /// </summary>
    public PlayerStats Stats { get; set; } = new() { PlayerId = Guid.Empty };

    /// <summary>
    /// Gets or sets a dictionary tracking how many Poms of each type this player used during a match.
    /// </summary>
    public ConcurrentDictionary<PomType, int> UsedPomTypes { get; set; } = new()
    {
        [PomType.WATER] = 0,
        [PomType.FIRE] = 0,
        [PomType.PLANT] = 0
    };

    /// <summary>
    /// Gets or sets the snapshot of this player's state for the current round.
    /// </summary>
    public RoundPlayerSnapshot RoundSnapshot { get; set; } = new();

    /// <summary>
    /// Adds berries to the player's balance and tracks it as income.
    /// </summary>
    public void AddBerries(int amount)
    {
        if (amount <= 0) return;
        Berries += amount;
        Stats.GainedBerries += amount;
    }

    /// <summary>
    /// Removes berries from the player's balance and tracks it as expenses.
    /// </summary>
    /// <returns>True if the berries were successfully spent, false otherwise (e.g., insufficient berries).</returns>
    public bool SpendBerries(int amount, bool feedingPoms = false)
    {
        if (amount <= 0) return false;
        if (Berries < amount) return false;

        Berries -= amount;
        if (!feedingPoms) Stats.SoldBerries += amount;
        return true;
    }

    /// <summary>
    /// Tracks which water routes have already been paid for this round (directional).
    /// </summary>
    public HashSet<((int x, int y) from, (int x, int y) to)> PaidWaterRoutes { get; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether this player is ready for the next phase.
    /// </summary>
    public bool IsReady { get; set; } // TODO: use or delete this property

    /// <summary>
    /// Gets or sets a value indicating whether this player has been eliminated from the game.
    /// </summary>
    public bool IsEliminated { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="IngamePlayer"/> class.
    /// </summary>
    /// <param name="client">The <see cref="ConnectedClient"/> to be wrapped.</param>
    public IngamePlayer(ConnectedClient client)
    {
        Client = client;
        Stats.PlayerId = client.PlayerId;
    }

    /// <summary>
    /// Tracks the number of times a water route was used.
    /// </summary>
    public void TrackSwim()
    {
        Stats.SwimAmount++;
    }

    /// <summary>
    /// Tracks a won fight.
    /// </summary>
    public void TrackWonFight()
    {
        Stats.WonFights++;
        WonFightsThisRound++;
    }

    /// <summary>
    /// Tracks a lost fight.
    /// </summary>
    public void TrackLostFight()
    {
        Stats.LostFights++;
    }

    /// <summary>
    /// Tracks the number of territories gained.
    /// </summary>
    public void TrackGainedTile() // TODO: check if startDistribution counts a gainedTile
    {
        Stats.GainedTiles++;
    }

    /// <summary>
    /// Tracks the number of territories lost.
    /// </summary>
    public void TrackLostTile()
    {
        Stats.LostTiles++;
    }

    /// <summary>
    /// Tracks the number of Poms bought or initially deployed and updates type-specific usage.
    /// </summary>
    /// <param name="type">The type of Pom bought.</param>
    /// <param name="count">The number of Poms bought.</param>
    public void TrackBoughtPoms(PomType type, int count)
    {
        if (count <= 0) return;
        Stats.BoughtPoms += count;
        UsedPomTypes[type] += count;
    }

    /// <summary>
    /// Determines and updates the most used Pom type for this player based on the tracked usage in <see cref="UsedPomTypes"/>.
    /// </summary>
    public void UpdateMostUsedPomType()
    {
        Stats.MostUsedPomType = UsedPomTypes
            .OrderByDescending(kvp => kvp.Value)
            .First().Key;
    }

    /// <summary>
    /// Tracks the number of Poms lost in combat.
    /// </summary>
    /// <param name="count">The number of Poms lost.</param>
    public void TrackLostPoms(int count)
    {
        if (count <= 0) return;
        Stats.LostPoms += count;
    }

    /// <summary>
    /// Tracks the number of Poms that fled because they were not fed.
    /// </summary>
    /// <param name="count">The number of Poms that fled.</param>
    public void TrackFledPoms(int count)
    {
        if (count <= 0) return;
        Stats.FledPoms += count;
    }

    /// <summary>
    /// Resets per-round player state, specifically cleared paid water routes.
    /// </summary>
    public void ResetRoundState()
    {
        PaidWaterRoutes.Clear();
    }

    /// <summary>
    /// Reconnects the new <see cref="ConnectedClient"/> to this <see cref="IngamePlayer"/> instance.
    /// </summary>
    /// <param name="client">The <see cref="ConnectedClient"/> to be reconnected.</param>
    public void ReconnectClient(ConnectedClient client) => this.Client = client;
}
