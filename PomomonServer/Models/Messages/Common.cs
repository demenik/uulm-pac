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
}
