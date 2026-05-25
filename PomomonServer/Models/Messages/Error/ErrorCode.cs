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

        /// <summary> A spectator client sent a Ready message. </summary>
        SPECTATOR_IS_NEVER_READY,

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

        /// <summary> A client requested a pause, but the game is already paused or a pause was already requested. </summary>
        PAUSE_ALREADY_REQUESTED,

        /// <summary> A client requested to unpause the game, but the game is not currently paused. </summary>
        GAME_ALREADY_UNPAUSED,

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

        /// <summary> The movement requires a water route but the client specified it doesn't. </summary>
        MOVE_REQUIRE_WATERROUTE,

        /// <summary> The client attempted to move or fight with a Pom they do not own. </summary>
        POM_NOT_OWNED_BY_PLAYER,

        /// <summary> The client attempted to issue a second order to a Pom that already has an order this phase. </summary>
        REPEAT_ORDERS_FOR_SAME_POM,

        /// <summary> The client attempted an action while the game is paused. </summary>
        CANT_DO_ACTION_WHILE_PAUSED,
    }

    /// <summary> Provides extension methods for the <see cref="ErrorCode"/> enumeration. </summary>
    public static class ErrorCodeExtensions
    {
        /// <summary>
        /// Returns a human-readable, descriptive English reason string for a specific <see cref="ErrorCode"/>.
        /// This string is suitable for logging or displaying to the user to explain why an action failed.
        /// </summary>
        /// <param name="code">The error code to translate into a reason string.</param>
        /// <returns>A descriptive string explaining the error; returns an empty string or "Unknown error" if the code is not recognized.</returns>
        public static string DefaultReason(this ErrorCode code) =>
            code switch
            {
                // ===================
                // Connection & Lobby Errors
                // ===================
                ErrorCode.SESSION_DOESNT_EXIST =>
                    "The requested session could not be found on this server.",
                ErrorCode.GAME_ALREADY_RUNNING =>
                    "Cannot join as a player because the game has already started.",
                ErrorCode.MAX_PLAYER_COUNT_REACHED =>
                    "The session is full. The maximum number of players has been reached.",
                ErrorCode.NAME_ALREADY_TAKEN =>
                    "The chosen username is already in use within this session.",
                ErrorCode.PLAYER_DOESNT_EXIST =>
                    "Reconnection failed: the specified player ID is not part of this session.",
                ErrorCode.RECONNECT_TOKEN_DOESNT_EXIST =>
                    "The provided reconnection token is invalid or has expired.",
                ErrorCode.CHARACTER_NOT_AVAILABLE =>
                    "The selected trainer is already occupied by another player.",
                ErrorCode.SPECTATORS_CANT_PICK_CHARACTERS =>
                    "Spectators are not allowed to select a trainer character.",
                ErrorCode.ALREADY_CONNECTED =>
                    "A connection for this client is already active in the session.",
                ErrorCode.PLAYER_ALREADY_READY =>
                    "Action forbidden: you have already marked yourself as ready.",
                ErrorCode.KICKED =>
                    "Access denied: you have been excluded from this session due to a protocol violation.",
                ErrorCode.SELECTED_SAME_CHARACTER =>
                    "You have already selected this trainer character.",
                ErrorCode.SPECTATOR_IS_NEVER_READY =>
                    "Spectators cannot signal readiness.",

                // ===================
                // General Game State Errors
                // ===================
                ErrorCode.CLIENT_NOT_CONNECTED =>
                    "Message rejected: client is not associated with an active session.",
                ErrorCode.INVALID_ENUM =>
                    "The provided value does not match any allowed enumeration constant.",
                ErrorCode.FORBIDDEN_PHASE_ACTION =>
                    "This action cannot be performed in the current game phase.",
                ErrorCode.TIMEOUT_ERROR =>
                    "Action timer expired: your turn was skipped and a strike has been recorded.",
                ErrorCode.SPECTATOR_CANT_SUBMIT_ACTION =>
                    "Spectators are restricted from submitting gameplay actions.",

                // ===================
                // Pause Errors
                // ===================
                ErrorCode.AI_UNABLE_TO_PAUSE =>
                    "AI clients are not permitted to request or end pauses.",
                ErrorCode.SPECTATORS_UNABLE_TO_PAUSE =>
                    "Spectators do not have the authority to pause or resume the game.",
                ErrorCode.CANT_PAUSE_IN_LOBBY =>
                    "Pausing is only available during active gameplay, not in the lobby.",
                ErrorCode.PAUSE_ALREADY_REQUESTED =>
                    "A pause is already active or has already been requested.",
                ErrorCode.GAME_ALREADY_UNPAUSED =>
                    "The game is not currently paused.",
                ErrorCode.CANT_DO_ACTION_WHILE_PAUSED =>
                    "Actions are not allowed while the game is paused.",

                // ===================
                // Placement Phase Errors
                // ===================
                ErrorCode.TERRITORY_POM_CAP_EXCEEDED_PLACEMENT =>
                    "Placement failed: this territory cannot hold any more Poms for your team.",
                ErrorCode.PLACEMENT_NOT_ALLOWED_TERRITORY =>
                    "You can only place new Poms in territories you currently control.",
                ErrorCode.INSUFFICIENT_RESOURCES_PLACEMENT =>
                    "You do not have enough berries to afford this Pom placement.",
                ErrorCode.POM_PLACEMENT_INVALID_TILE =>
                    "The specified coordinates are not a valid territory for placement.",

                // ===================
                // Movement Phase Errors
                // ===================
                ErrorCode.INVALID_MOVE_NON_ADJACENT =>
                    "Poms can only move to adjacent territories or via connected water routes.",
                ErrorCode.INSUFFICIENT_RESOURCES_MOVEMENT =>
                    "Insufficient berries to pay the required water route toll.",
                ErrorCode.MOVED_POM_DOESNT_EXIST =>
                    "The movement command refers to a Pom that does not exist.",
                ErrorCode.TERRITORY_POM_CAP_EXCEEDED_MOVEMENT =>
                    "Movement failed: the target territory has reached your team's Pom capacity.",
                ErrorCode.POM_NOT_ON_TERRITORY_MOVE =>
                    "The Pom is not located at the specified starting coordinates.",
                ErrorCode.MOVE_NOT_A_WATERROUTE =>
                    "No valid water route exists between these territories.",
                ErrorCode.POM_MOVE_INVALID_TILE =>
                    "A playing client tries to move a Pom from or to a non-existing field.",
                ErrorCode.MOVE_REQUIRE_WATERROUTE =>
                    "A playing client tries to move a Pom. The path goes over a water route, but the message sent by the client specifies that no water route is needed.",
                ErrorCode.POM_NOT_OWNED_BY_PLAYER =>
                    "You do not have ownership of the specified Pom.",
                ErrorCode.REPEAT_ORDERS_FOR_SAME_POM =>
                    "This Pom has already been assigned an action in the current phase.",

                // ===================
                // Combat Phase Errors
                // ===================
                ErrorCode.POM_FIGHT_INVALID_TILE =>
                    "Combat cannot be declared on the specified tile.",
                ErrorCode.POM_FIGHT_NO_TROOPS =>
                    "You cannot attack from a territory where you have no Poms.",
                ErrorCode.ALREADY_ATTACKING_PLAYER_ON_TERRITORY =>
                    "You have already declared an attack on this territory in this phase.",
                ErrorCode.TARGET_HAS_NO_POM_ON_TERRITORY =>
                    "The targeted player does not have any Poms in this territory.",

                _ => "An unknown error occurred.",
            };
    }
}
