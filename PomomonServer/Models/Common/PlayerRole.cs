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
}
