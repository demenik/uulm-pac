using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents a single Pomomon entity with its identity, ownership, and grid position.
    /// </summary>
    public class Pom
    {
        /// <summary>
        /// Gets or sets the unique identifier for this Pomomon. Assigned by the server.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("pomId")]
        public required Guid PomId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the player who currently owns this Pom.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("ownerId")]
        public required Guid OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the elemental type of the Pom (e.g., FIRE, WATER, PLANT).
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("type")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public required PomType Type { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate of the Pom on the board.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("x")]
        public int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the Pom on the board.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("y")]
        public int Y { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Pom was fed during the supply phase.
        /// </summary>
        [JsonRequired]
        [JsonPropertyName("fed")]
        public bool Fed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Pom was created in the current round.
        /// New Poms are protected from fleeing in their first EndPhase.
        /// </summary>
        [JsonIgnore]
        public bool IsNewThisRound { get; set; } = true;
    }

    /// <summary>
    /// Defines the element types a Pom can be.
    /// </summary>
    public enum PomType
    {
        /// <summary>
        /// Water Pomomon Type.
        /// </summary>
        WATER,

        /// <summary>
        /// Plant Pomomon Type.
        /// </summary>
        PLANT,

        /// <summary>
        /// Fire Pomomon Type.
        /// </summary>
        FIRE,
    }

    /// <summary>
    /// Represents the result of an elemental type matchup.
    /// </summary>
    public enum EffectivenessType
    {
        /// <summary> The attacker has an advantage. </summary>
        ADVANTAGE,

        /// <summary> The matchup is neutral. </summary>
        NEUTRAL,

        /// <summary> The attacker has a disadvantage. </summary>
        DISADVANTAGE,
    }

    /// <summary>
    /// Provides extension methods for the <see cref="PomType"/> enum.
    /// </summary>
    public static class PomTypeExtensions
    {
        /// <summary>
        /// Determines the effectiveness of this Pom type when attacking a target Pom type.
        /// </summary>
        /// <param name="attacker">The type of the attacking Pom.</param>
        /// <param name="target">The type of the target Pom.</param>
        /// <returns>The effectiveness of the matchup (Advantage, Neutral, or Disadvantage).</returns>
        public static EffectivenessType GetEffectivenessAgainst(
            this PomType attacker,
            PomType target
        )
        {
            if (attacker == target)
            {
                return EffectivenessType.NEUTRAL;
            }

            return (attacker, target) switch
            {
                (PomType.FIRE, PomType.PLANT) => EffectivenessType.ADVANTAGE,
                (PomType.PLANT, PomType.WATER) => EffectivenessType.ADVANTAGE,
                (PomType.WATER, PomType.FIRE) => EffectivenessType.ADVANTAGE,
                _ => EffectivenessType.DISADVANTAGE,
            };
        }
    }
}
