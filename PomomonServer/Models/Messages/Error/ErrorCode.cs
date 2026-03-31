namespace PomomonServer.Models
{
    // ... (Keep the other Enums: MessageType, PomType, PlayerRole, CharacterType, PhaseType, WinReason)

    /// <summary>
    /// Defines machine-readable error codes for specific failure scenarios.
    /// Sent within the ERROR message data payload.
    /// </summary>
    public enum ErrorCode
    {
        // ===================
        // Connection & Lobby Errors
        // ===================

        /// <summary> The specified session does not exist on this server. </summary>
        SESSION_DOESNT_EXIST,

        /// <summary> Client tried to join as a player, but the game is already running. </summary>
        GAME_ALREADY_RUNNING,

        /// <summary> Client tried to join as a player, but the session has reached its maximum player capacity. </summary>
        MAX_PLAYER_COUNT_REACHED,

        /// <summary> The requested username is already taken in this session. </summary>
        NAME_ALREADY_TAKEN,

        /// <summary> The specified player ID for reconnection does not belong to this session. </summary>
        PLAYER_DOESNT_EXIST,

        /// <summary> The provided reconnect token is invalid or missing. </summary>
        RECONNECT_TOKEN_DOESNT_EXIST,

        /// <summary> The requested character is already selected by another player. </summary>
        CHARACTER_NOT_AVAILABLE,

        /// <summary> Spectators are not allowed to pick a character. </summary>
        SPECTATORS_CANT_PICK_CHARACTERS,

        /// <summary> The client is already connected to this session (duplicate CONNECT or RECONNECT). </summary>
        ALREADY_CONNECTED,

        /// <summary> The client attempted an action (like changing character) but is already marked as READY. </summary>
        PLAYER_ALREADY_READY,

        /// <summary> The client attempted to reconnect after being kicked/banned from the session by the server. </summary>
        KICKED,

        /// <summary> The client is already marked as selected the exact same character (ignoring NONE). </summary>
        SELECTED_SAME_CHARACTER,

        // ===================
        // General Game State Errors
        // ===================

        /// <summary> The client sent an in-game or lobby message but is not actually connected to any session. </summary>
        CLIENT_NOT_CONNECTED,

        /// <summary> The client provided an invalid enum value (e.g., "ELECTRO" instead of "ELECTRIC"). </summary>
        INVALID_ENUM,

        /// <summary> The client sent an action that is not permitted in the current phase. </summary>
        FORBIDDEN_PHASE_ACTION,

        /// <summary> The client failed to submit their action within the action timer window. Results in a strike. </summary>
        TIMEOUT_ERROR,

        /// <summary> Spectators are not allowed to submit gameplay actions (Placement, Movement, Fight). </summary>
        SPECTATOR_CANT_SUBMIT_ACTION,

        // ===================
        // Pause Errors
        // ===================

        /// <summary> An AI client attempted to request or cancel a pause, which is forbidden. </summary>
        AI_UNABLE_TO_PAUSE,

        /// <summary> A Spectator client attempted to request or cancel a pause, which is forbidden. </summary>
        SPECTATORS_UNABLE_TO_PAUSE,

        /// <summary> A client attempted to pause the game while still in the Lobby phase. </summary>
        CANT_PAUSE_IN_LOBBY,

        // ===================
        // Placement Phase Errors
        // ===================

        /// <summary> The placement would exceed the maximum allowed number of Poms on a single territory. </summary>
        TERRITORY_POM_CAP_EXCEEDED_PLACEMENT,

        /// <summary> The client attempted to place Poms on a territory they do not currently control. </summary>
        PLACEMENT_NOT_ALLOWED_TERRITORY,

        /// <summary> The client does not have enough berries to cover the cost of the requested placements. </summary>
        INSUFFICIENT_RESOURCES_PLACEMENT,

        /// <summary> The client attempted to place a Pom on an invalid tile (e.g., water or out of bounds). </summary>
        POM_PLACEMENT_INVALID_TILE,

        // ===================
        // Movement Phase Errors
        // ===================

        /// <summary> The target territory for movement is neither adjacent nor accessible via a valid water route. </summary>
        INVALID_MOVE_NON_ADJACENT,

        /// <summary> The client does not have enough berries to pay the toll for a water route movement. </summary>
        INSUFFICIENT_RESOURCES_MOVEMENT,

        /// <summary> The Pom specified for movement does not exist. </summary>
        MOVED_POM_DOESNT_EXIST,

        /// <summary> The movement would exceed the maximum allowed number of Poms on the target territory. </summary>
        TERRITORY_POM_CAP_EXCEEDED_MOVEMENT,

        /// <summary> The Pom specified for movement is not located at the declared 'from' coordinates. </summary>
        POM_NOT_ON_TERRITORY_MOVE,

        /// <summary> The client declared 'waterRoute = true', but no valid water route exists between the coordinates. </summary>
        MOVE_NOT_A_WATERROUTE,

        /// <summary> The client attempted to move a Pom to or from an invalid tile (e.g., out of bounds). </summary>
        POM_MOVE_INVALID_TILE,

        // ===================
        // Combat Phase Errors
        // ===================

        /// <summary> The client declared an attack on an invalid tile (e.g., water or out of bounds). </summary>
        POM_FIGHT_INVALID_TILE,

        /// <summary> The client declared an attack from a territory where they have no Poms. </summary>
        POM_FIGHT_NO_TROOPS,

        /// <summary> The client attempted to declare multiple attacks against different players on the exact same territory. </summary>
        ALREADY_ATTACKING_PLAYER_ON_TERRITORY,

        /// <summary> The client declared an attack on a territory, but the specified target player has no Poms there. </summary>
        TARGET_HAS_NO_POM_ON_TERRITORY,
    }
}
