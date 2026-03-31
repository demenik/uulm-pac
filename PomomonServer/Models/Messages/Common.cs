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
}
