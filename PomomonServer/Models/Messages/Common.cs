using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Defines the roles a client can take when connecting to a session.
    /// </summary>
    public enum PlayerRole
    {
        /// <summary> A human player participating in the match. </summary>
        PLAYER,

        /// <summary> An artificial intelligence participating in the match. </summary>
        AI,

        /// <summary> A passive observer who does not participate in the gameplay. </summary>
        SPECTATOR,
    }

    /// <summary>
    /// Defines the available characters (trainers) a player can choose in the lobby.
    /// </summary>
    public enum CharacterType
    {
        /// <summary> Character: Lukas </summary>
        LUKAS,

        /// <summary> Character: Raphael </summary>
        RAPHAEL,

        /// <summary> Character: Jana </summary>
        JANA,

        /// <summary> Character: Lara </summary>
        LARA,

        /// <summary> Character: Moritz </summary>
        MORITZ,

        /// <summary> Character: Simon </summary>
        SIMON,

        /// <summary> Character: Ines </summary>
        INES,

        /// <summary> Character: Sabrina </summary>
        SABRINA,

        /// <summary> Character: Mika </summary>
        MIKA,

        /// <summary> Character: Valentin </summary>
        VALENTIN,

        /// <summary> Represents no character selection; results in a random choice upon game start. </summary>
        NONE,
    }

    /// <summary>
    /// Represents a specific tile on the board and identifies its current owner.
    /// </summary>
    public class Territory
    {
        /// <summary>
        /// Gets or sets the ID of the player who owns this territory.
        /// Is null if the territory is unclaimed.
        /// </summary>
        [JsonPropertyName("ownerId")]
        public Guid? OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the X-coordinate of the territory field.
        /// </summary>
        [JsonPropertyName("x")]
        public int X { get; set; }

        /// <summary>
        /// Gets or sets the Y-coordinate of the territory field.
        /// </summary>
        [JsonPropertyName("y")]
        public int Y { get; set; }
    }

    /// <summary>
    /// Defines the distinct phases within a single game round.
    /// </summary>
    public enum PhaseType
    {
        /// <summary> Players receive berries and feed their Poms. </summary>
        SUPPLY_PHASE,

        /// <summary> Players purchase and place new Poms on their territory. </summary>
        PLACEMENT_PHASE,

        /// <summary> Players move their Poms across the board. </summary>
        MOVEMENT_PHASE,

        /// <summary> Combat is declared and resolved between Poms on the same tiles. </summary>
        FIGHT_PHASE,

        /// <summary> Cleanup phase where unfed Poms are removed and eliminations are processed. </summary>
        END_PHASE,
    }
}
