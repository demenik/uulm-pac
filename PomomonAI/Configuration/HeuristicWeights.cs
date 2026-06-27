namespace PomomonAI.Configuration;

/// <summary>
/// Holds heuristic weights for the AI. Can be loaded from JSON and passed to MCTS.
/// </summary>
public class HeuristicWeights
{
    /// <summary> Weight for controlling Arenas. </summary>
    public double Arenas { get; set; } = 749.4;

    /// <summary> Weight for controlling standard Tiles. </summary>
    public double Tiles { get; set; } = 75.0;

    /// <summary> Weight for controlling Berry Farms. </summary>
    public double Farms { get; set; } = 663.1;

    /// <summary> Weight for the ratio of Poms. </summary>
    public double Poms { get; set; } = 64.5;

    /// <summary> Weight for the starvation penalty. </summary>
    public double Starvation { get; set; } = 1.5;

    /// <summary> Weight for the distance of Poms to Arenas. </summary>
    public double Dist { get; set; } = 150.0;

    /// <summary> Weight for Terrain advantages of Poms. </summary>
    public double Terrain { get; set; } = 6.5;

    /// <summary> Weight for Type advantages against enemies. </summary>
    public double TypeAdv { get; set; } = 0.0;

    /// <summary> Normalization constant for the final score. </summary>
    public double K { get; set; } = 1000.0;

    /// <summary> Weight for a secured arena. </summary>
    public double SecuredArena { get; set; } = 913.5;

    /// <summary> Hex-radius to check for enemies to consider an arena secured. </summary>
    public int SecuredArenaRadius { get; set; } = 5;

    /// <summary>
    /// Default heuristic weights based on hardcoded baseline.
    /// </summary>
    public static HeuristicWeights Default => new HeuristicWeights();
}
