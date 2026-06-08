namespace PomomonAI.DUCT;

/// <summary>
/// Stores marginal statistics for a specific player's action, decoupled from the full simultaneous state.
/// Used to calculate UCB1 values per player independently.
/// </summary>
public struct DuctStatistics
{
    /// <summary>
    /// The number of times this specific action was chosen during visits to the node.
    /// </summary>
    public int Visits;

    /// <summary>
    /// The accumulated reward from simulations where this specific action was chosen.
    /// </summary>
    public float TotalReward;

    /// <summary>
    /// Adds the result of a simulation to the statistics.
    /// </summary>
    /// <param name="reward">The reward obtained from the simulation.</param>
    public void AddResult(float reward)
    {
        Visits++;
        TotalReward += reward;
    }

    /// <summary>
    /// Calculates the average reward. Returns 0 if there are no visits.
    /// </summary>
    public float AverageReward => Visits > 0 ? TotalReward / Visits : 0f;
}
