namespace PomomonAI.Configuration;

/// <summary>
/// Holds heuristic weights for the AI. Can be loaded from JSON and passed to MCTS.
/// </summary>
public class HeuristicWeights
{
    /// <summary> Weight for controlling Arenas. </summary>
    public double Arenas { get; set; } = 149.7;

    /// <summary> Weight for controlling standard Tiles. </summary>
    public double Tiles { get; set; } = 15.2;

    /// <summary> Weight for controlling Berry Farms. </summary>
    public double Farms { get; set; } = 22.7;

    /// <summary> Weight for the ratio of Poms. </summary>
    public double Poms { get; set; } = 46.4;

    /// <summary> Weight for the starvation penalty. </summary>
    public double Starvation { get; set; } = 5.0;

    /// <summary> Weight for the distance of Poms to Arenas. </summary>
    public double Dist { get; set; } = 39.9;

    /// <summary> Weight for Terrain advantages of Poms. </summary>
    public double Terrain { get; set; } = 28.1;

    /// <summary> Weight for Type advantages against enemies. </summary>
    public double TypeAdv { get; set; } = 6.0;

    /// <summary> Normalization constant for the final score. </summary>
    public double K { get; set; } = 1000.0;

    /// <summary> Weight for a secured arena. </summary>
    public double SecuredArena { get; set; } = 2500.0;

    /// <summary> Hex-radius to check for enemies to consider an arena secured. </summary>
    public int SecuredArenaRadius { get; set; } = 5;

    /// <summary> Weight for the killer bonus (eliminating almost dead enemies). </summary>
    public double KillBonus { get; set; } = 50.0;

    /// <summary> The threshold of Poms below which an enemy is considered "almost dead" and triggers the KillBonus. </summary>
    public int MaxRelevantPoms { get; set; } = 5;

    /// <summary>
    /// Default heuristic weights based on hardcoded baseline.
    /// </summary>
    public static HeuristicWeights Default => new HeuristicWeights();
}
