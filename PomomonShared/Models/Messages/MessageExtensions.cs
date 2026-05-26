using System.Text.Json;
using System.Text.Json.Serialization;

namespace PomomonShared.Models;

/// <summary>
/// Defines the role of the current application in the network architecture.
/// Used to determine which messages can be sent or received.
/// </summary>
public enum NetworkRole
{
    /// <summary> The application is the authoritative server. </summary>
    Server,

    /// <summary> The application is a client (User-Client or AI-Client). </summary>
    Client,
}

/// <summary>
/// Provides extension methods for network models to simplify message creation.
/// </summary>
public static class MessageExtensions
{
    /// <summary>
    /// Configures the global network role for message validation.
    /// Determines which messages are allowed to be sent and received.
    /// </summary>
    public static NetworkRole Role { get; set; } = NetworkRole.Server;

    /// <summary>
    /// Automatically wraps a data payload into a <see cref="BaseMessage{T}"/> with the correct <see cref="MessageType"/>.
    /// Acts as a safety filter: Ensures that the server ONLY sends allowed server-to-client messages.
    /// </summary>
    /// <typeparam name="T">The type of the data payload.</typeparam>
    /// <param name="payload">The data object to be sent.</param>
    /// <returns>A fully initialized BaseMessage ready for serialization.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the server attempts to send a client-only message.</exception>
    public static BaseMessage<T> ToMessage<T>(this T payload)
    {
        var message = payload.UncheckedToMessage();

        bool isServerMessage = message.Type switch
        {
            MessageType.CONNECTED => true,
            MessageType.HELLO_CLIENT => true,
            MessageType.GAME_START => true,
            MessageType.PLAYER_INFO => true,
            MessageType.PAUSED => true,
            MessageType.SUPPLY_UPDATE => true,
            MessageType.PLACE_UPDATE => true,
            MessageType.MOVE_UPDATE => true,
            MessageType.FIGHT_UPDATE => true,
            MessageType.END_MESSAGE => true,
            MessageType.GAMESTATE => true,
            MessageType.PHASE_START => true,
            MessageType.VICTORY => true,
            MessageType.ERROR => true,
            MessageType.INVALID_MESSAGE => true,
            _ => false,
        };

        bool isAllowed = Role == NetworkRole.Server ? isServerMessage : !isServerMessage;
        if (!isAllowed)
        {
            throw new InvalidOperationException(
                $"A {Role} is not allowed to send messageType: {message.Type}. If this is intentional, use UncheckedToMessage()."
            );
        }

        return message;
    }

    /// <summary>
    /// Automatically wraps a data payload into a <see cref="BaseMessage{T}"/> without enforcing protocol direction rules.
    /// Useful for Unit Tests where the test acts as a client generating client-to-server messages.
    /// </summary>
    /// <typeparam name="T">The type of the data payload.</typeparam>
    /// <param name="payload">The data object to be wrapped.</param>
    /// <returns>A fully initialized BaseMessage.</returns>
    /// <exception cref="ArgumentException">Thrown if no MessageType mapping exists for the provided type.</exception>
    public static BaseMessage<T> UncheckedToMessage<T>(this T payload)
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

    private static readonly JsonSerializerOptions DeserializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Parses a raw JSON string into its corresponding <see cref="MessageType"/> and strongly-typed payload object.
    /// This method acts as a security filter and will ONLY allow messages that clients are explicitly permitted to send.
    /// </summary>
    /// <param name="json">The incoming JSON string from the WebSocket.</param>
    /// <returns>A tuple containing the identified MessageType and the deserialized data payload.</returns>
    /// <exception cref="JsonException">Thrown if the JSON is malformed, missing fields, or if the client attempts to send a server-only message.</exception>
    public static (MessageType Type, object Payload) ParseMessage(this string json)
    {
        var (type, payload) = json.UncheckedParseMessage();

        // Validate that the incoming message is allowed to be sent by a client
        bool isClientMessage = type switch
        {
            MessageType.HELLO_SERVER => true,
            MessageType.CONNECT => true,
            MessageType.RECONNECT => true,
            MessageType.CHARACTER_CHOSEN => true,
            MessageType.LEAVE_SESSION => true,
            MessageType.READY => true,
            MessageType.PAUSE_REQUEST => true,
            MessageType.POM_PLACEMENT => true,
            MessageType.POM_MOVEMENT => true,
            MessageType.POM_FIGHT => true,
            _ => false,
        };

        bool isAllowed = Role == NetworkRole.Server ? isClientMessage : !isClientMessage;
        if (!isAllowed)
        {
            throw new JsonException(
                $"A {Role} is not allowed to receive messageType: {type}. If this is intentional, use UncheckedParseMessage()."
            );
        }

        return (type, payload);
    }

    /// <summary>
    /// Parses a raw JSON string into its corresponding <see cref="MessageType"/> and strongly-typed payload object
    /// without enforcing client-origin restrictions. This can be used for parsing server-sent messages in unit tests.
    /// </summary>
    /// <param name="json">The raw JSON string to parse.</param>
    /// <returns>A tuple containing the identified MessageType and the deserialized data payload.</returns>
    /// <exception cref="JsonException">Thrown if the JSON is malformed, missing required fields, or has an unknown type.</exception>
    public static (MessageType Type, object Payload) UncheckedParseMessage(this string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        if (
            !root.TryGetProperty("messageType", out var typeElement)
            || typeElement.ValueKind != JsonValueKind.String
        )
        {
            throw new JsonException("Missing or invalid 'messageType' field.");
        }

        var typeString = typeElement.GetString();
        if (!Enum.TryParse<MessageType>(typeString, true, out var messageType))
        {
            throw new JsonException($"Unknown messageType: {typeString}");
        }

        if (!root.TryGetProperty("data", out var dataElement))
        {
            throw new JsonException("Missing 'data' field.");
        }

        object? payload = messageType switch
        {
            // ===== Client-to-Server Messages =====
            MessageType.CONNECT => dataElement.Deserialize<ConnectData>(
                DeserializerOptions
            ),
            MessageType.HELLO_SERVER => dataElement.Deserialize<HelloServerData>(
                DeserializerOptions
            ),
            MessageType.RECONNECT => dataElement.Deserialize<ReconnectData>(
                DeserializerOptions
            ),
            MessageType.CHARACTER_CHOSEN => dataElement.Deserialize<CharacterChosenData>(
                DeserializerOptions
            ),
            MessageType.LEAVE_SESSION => dataElement.Deserialize<LeaveSessionData>(
                DeserializerOptions
            ),
            MessageType.READY => dataElement.Deserialize<ReadyData>(
                DeserializerOptions
            ),
            MessageType.PAUSE_REQUEST => dataElement.Deserialize<PauseRequestData>(
                DeserializerOptions
            ),
            MessageType.POM_PLACEMENT => dataElement.Deserialize<PomPlacementData>(
                DeserializerOptions
            ),
            MessageType.POM_MOVEMENT => dataElement.Deserialize<PomMovementData>(
                DeserializerOptions
            ),
            MessageType.POM_FIGHT => dataElement.Deserialize<PomFightData>(
                DeserializerOptions
            ),

            // ===== Server-to-Client Messages =====
            MessageType.CONNECTED => dataElement.Deserialize<ConnectedData>(
                DeserializerOptions
            ),
            MessageType.HELLO_CLIENT => dataElement.Deserialize<HelloClientData>(
                DeserializerOptions
            ),
            MessageType.GAME_START => dataElement.Deserialize<GameStartData>(
                DeserializerOptions
            ),
            MessageType.PLAYER_INFO => dataElement.Deserialize<PlayerInfoData>(
                DeserializerOptions
            ),
            MessageType.PAUSED => dataElement.Deserialize<PausedData>(
                DeserializerOptions
            ),
            MessageType.SUPPLY_UPDATE => dataElement.Deserialize<SupplyUpdateData>(
                DeserializerOptions
            ),
            MessageType.PLACE_UPDATE => dataElement.Deserialize<PlaceUpdateData>(
                DeserializerOptions
            ),
            MessageType.MOVE_UPDATE => dataElement.Deserialize<MoveUpdateData>(
                DeserializerOptions
            ),
            MessageType.FIGHT_UPDATE => dataElement.Deserialize<FightUpdateData>(
                DeserializerOptions
            ),
            MessageType.END_MESSAGE => dataElement.Deserialize<EndMessageData>(
                DeserializerOptions
            ),
            MessageType.GAMESTATE => dataElement.Deserialize<GameStateData>(
                DeserializerOptions
            ),
            MessageType.PHASE_START => dataElement.Deserialize<PhaseStartData>(
                DeserializerOptions
            ),
            MessageType.VICTORY => dataElement.Deserialize<VictoryData>(
                DeserializerOptions
            ),
            MessageType.ERROR => dataElement.Deserialize<ErrorData>(
                DeserializerOptions
            ),
            MessageType.INVALID_MESSAGE => dataElement.Deserialize<InvalidMessageData>(
                DeserializerOptions
            ),

            _ => throw new JsonException(
                $"No deserialization logic found for messageType: {messageType}"
            ),
        };

        if (payload == null)
        {
            throw new JsonException($"Payload for {messageType} could not be deserialized.");
        }

        return (messageType, payload);
    }
}
