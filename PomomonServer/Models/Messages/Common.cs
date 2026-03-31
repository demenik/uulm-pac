using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Defines the available message types in the network protocol.
    /// </summary>
    public enum MessageType
    {
        // ===================
        // Connection Messages
        // ===================

        /// <summary> Sent by the client to request joining a session. </summary>
        CONNECT,

        /// <summary> Sent by the server to confirm a successful connection. </summary>
        CONNECTED,

        /// <summary> Sent by the server to provide available session information to the client. </summary>
        HELLO_CLIENT,

        /// <summary> Sent by the client as the initial request to the server for session information. </summary>
        HELLO_SERVER,

        /// <summary> Sent by the client to rejoin an ongoing session after a disconnect. </summary>
        RECONNECT,

        // ==============
        // Lobby Messages
        // ==============

        /// <summary> Sent by the client to select or change their character in the lobby. </summary>
        CHARACTER_CHOSEN,

        /// <summary> Sent by the server to all clients once the game officially begins. </summary>
        GAME_START,

        /// <summary> Sent by the client to gracefully leave the current session. </summary>
        LEAVE_SESSION,

        /// <summary> Sent by the server to broadcast current player and session information. </summary>
        PLAYER_INFO,

        /// <summary> Sent by the client to signal or withdraw readiness to start the game. </summary>
        READY,

        // ==============
        // Pause Messages
        // ==============

        /// <summary> Sent by a client to request pausing or resuming the game. </summary>
        PAUSE_REQUEST,

        /// <summary> Sent by the server to broadcast that the game has been paused or resumed. </summary>
        PAUSED,

        // ===============
        // Ingame Messages
        // ===============

        // 1. Supply Phase

        /// <summary> Sent by the server to update clients on poms and player berry resources. </summary>
        SUPPLY_UPDATE,

        // 2. Placement Phase

        /// <summary> Sent by the server to inform clients about newly placed Poms and berry expenditures during the placement phase. </summary>
        PLACE_UPDATE,

        /// <summary> Sent by the client to request the placement of new Poms on the board. </summary>
        POM_PLACEMENT,

        // 3. Movement Phase

        /// <summary> Sent by the server to broadcast the final positions of Poms after the movement phase and updated resources. </summary>
        MOVE_UPDATE,

        /// <summary> Sent by the client to request moving specific Poms across the board. </summary>
        POM_MOVEMENT,

        // 4. Fighting Phase

        /// <summary> Sent by the server to broadcast the results of all combats in the current phase. </summary>
        FIGHT_UPDATE,

        /// <summary> Sent by the client to declare attacks on specific territories during the combat phase. </summary>
        POM_FIGHT,

        // 5. End Phasse

        /// <summary> Sent by the server at the end of a round to communicate released Poms, territory changes, and eliminations. </summary>
        END_MESSAGE,

        // Common

        /// <summary> Sent by the server to synchronize the complete state of the session across all clients. </summary>
        GAMESTATE,

        /// <summary> Sent by the server to signal the beginning of a new game phase and sync timers. </summary>
        PHASE_START,

        /// <summary> Sent by the server when a player wins or the match ends due to limits. </summary>
        VICTORY,

        // ==============
        // Error Messages
        // ==============

        /// <summary> Sent by the server when a client message is semantically invalid or violates rules. </summary>
        ERROR,

        /// <summary> Sent by the server when a client message is syntactically malformed or non-standard. </summary>
        INVALID_MESSAGE,
    }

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
