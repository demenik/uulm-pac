using System.Text.Json;
using PomomonAI.Tools;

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

/// <summary>
/// Holds the three distinct profiles for dynamic mode switching.
/// </summary>
public class HeuristicWeightsProfiles
{
    /// <summary>
    /// Weights used when the game is roughly balanced.
    /// </summary>
    public HeuristicWeights Balanced { get; set; } = HeuristicWeights.Default;

    /// <summary>
    /// Weights used when the AI is clearly winning, focusing on safe plays and securing arenas.
    /// </summary>
    public HeuristicWeights Advantage { get; set; } = HeuristicWeights.Default;

    /// <summary>
    /// Weights used when the AI is losing, focusing on high-variance and aggressive plays.
    /// </summary>
    public HeuristicWeights Comeback { get; set; } = HeuristicWeights.Default;

    /// <summary>
    /// Weights used exclusively for objective game state evaluation (mode-switching).
    /// </summary>
    public HeuristicWeights Strict { get; set; } = HeuristicWeights.Default;

    /// <summary>
    /// Loads the profiles from the given directory. Falls back to default if files are missing.
    /// </summary>
    public static HeuristicWeightsProfiles LoadFromFolder(string? folderPath)
    {
        var profiles = new HeuristicWeightsProfiles();

        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            if (!string.IsNullOrWhiteSpace(folderPath))
                Log.Warning($"Weights folder '{folderPath}' not found. Using default weights.");
            return profiles;
        }

        profiles.Balanced =
            LoadProfile(Path.Combine(folderPath, "balanced.json")) ?? profiles.Balanced;
        profiles.Advantage =
            LoadProfile(Path.Combine(folderPath, "advantage.json")) ?? profiles.Advantage;
        profiles.Comeback =
            LoadProfile(Path.Combine(folderPath, "comeback.json")) ?? profiles.Comeback;

        profiles.Strict = new HeuristicWeights
        {
            Arenas = profiles.Balanced.Arenas,
            Tiles = profiles.Balanced.Tiles,
            Farms = profiles.Balanced.Farms,
            Poms = profiles.Balanced.Poms,
            Starvation = profiles.Balanced.Starvation,
            Dist = 0.0,
            Terrain = 0.0,
            TypeAdv = 0.0,
            K = profiles.Balanced.K,
            SecuredArena = profiles.Balanced.SecuredArena,
            SecuredArenaRadius = profiles.Balanced.SecuredArenaRadius,
            KillBonus = profiles.Balanced.KillBonus,
            MaxRelevantPoms = profiles.Balanced.MaxRelevantPoms,
        };

        Log.Info($"Loaded weights from {folderPath}");
        return profiles;
    }

    private static HeuristicWeights? LoadProfile(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        try
        {
            string json = File.ReadAllText(filePath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<HeuristicWeights>(json, options);
        }
        catch (Exception ex)
        {
            Log.Warning($"Failed to load weights from {filePath}: {ex.Message}");
            return null;
        }
    }
}
