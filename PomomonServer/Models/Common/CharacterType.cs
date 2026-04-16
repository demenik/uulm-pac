namespace PomomonServer.Models
{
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
