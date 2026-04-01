namespace PomomonServer.Models
{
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
