namespace PomomonServer.Models
{
    /// <summary>
    /// Provides extension methods for network models to simplify message creation.
    /// </summary>
    public static class MessageExtensions
    {
        /// <summary>
        /// Automatically wraps a data payload into a BaseMessage with the correct MessageType.
        /// </summary>
        /// <typeparam name="T">The type of the data payload (e.g., ErrorData).</typeparam>
        /// <param name="payload">The data object to be sent.</param>
        /// <returns>A fully initialized BaseMessage ready for serialization.</returns>
        /// <exception cref="ArgumentException">Thrown if no MessageType mapping exists for the provided type.</exception>
        public static BaseMessage<T> ToMessage<T>(this T payload)
        {
            MessageType type = payload switch
            {
                // Connection Messages
                ConnectData _ => MessageType.CONNECT,
                ConnectedData _ => MessageType.CONNECTED,
                HelloClientData _ => MessageType.HELLO_CLIENT,
                HelloServerData _ => MessageType.HELLO_SERVER,
                ReconnectData _ => MessageType.RECONNECT,

                // Lobby Messages
                CharacterChosenData _ => MessageType.CHARACTER_CHOSEN,
                GameStartData _ => MessageType.GAME_START,
                LeaveSessionData _ => MessageType.LEAVE_SESSION,
                PlayerInfoData _ => MessageType.PLAYER_INFO,
                ReadyData _ => MessageType.READY,

                // Pause Messages
                PauseRequestData _ => MessageType.PAUSE_REQUEST,
                PausedData _ => MessageType.PAUSED,

                // Ingame Messages
                // 1. Supply Phase
                SupplyUpdateData _ => MessageType.SUPPLY_UPDATE,
                // 2. Placement Phase
                PlaceUpdateData _ => MessageType.PLACE_UPDATE,
                PomPlacementData _ => MessageType.POM_PLACEMENT,
                // 3. Movement Phase
                MoveUpdateData _ => MessageType.MOVE_UPDATE,
                PomMovementData _ => MessageType.POM_MOVEMENT,
                // 4. Fighting Phase
                FightUpdateData _ => MessageType.FIGHT_UPDATE,
                PomFightData _ => MessageType.POM_FIGHT,
                // 5. End Phase
                EndMessageData _ => MessageType.END_MESSAGE,
                // Common
                GameStateData _ => MessageType.GAMESTATE,
                PhaseStartData _ => MessageType.PHASE_START,
                VictoryData _ => MessageType.VICTORY,

                // Error Messages
                ErrorData _ => MessageType.ERROR,
                InvalidMessageData _ => MessageType.INVALID_MESSAGE,

                // Fallback for unmapped types
                _ => throw new ArgumentException(
                    $"No MessageType mapping found for type {typeof(T).Name}."
                ),
            };

            return new BaseMessage<T> { Type = type, Data = payload };
        }
    }
}
