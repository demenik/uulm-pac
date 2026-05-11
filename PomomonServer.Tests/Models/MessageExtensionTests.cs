using System;
using System.Text.Json;
using Xunit;
using PomomonServer.Models;

namespace PomomonServer.Tests.Models
{
    public class MessageExtensionTests
    {
        [Fact]
        public void ToMessage_AllowsServerMessages()
        {
            var data = new HelloClientData { Sessions = new() };
            var message = data.ToMessage();
            Assert.Equal(MessageType.HELLO_CLIENT, message.Type);
        }

        [Fact]
        public void ToMessage_ThrowsForClientMessages()
        {
            var data = new ConnectData { SessionId = Guid.NewGuid(), Name = "Ash", Role = PlayerRole.PLAYER };
            Assert.Throws<InvalidOperationException>(() => data.ToMessage());
        }

        [Fact]
        public void UncheckedToMessage_ThrowsForUnknownType()
        {
            var unknown = new { Secret = 42 };
            Assert.Throws<ArgumentException>(() => unknown.UncheckedToMessage());
        }

        [Fact]
        public void ParseMessage_AllowsClientMessages()
        {
            var json = "{\"messageType\":\"HELLO_SERVER\",\"data\":{}}";
            var (type, payload) = json.ParseMessage();
            Assert.Equal(MessageType.HELLO_SERVER, type);
            Assert.IsType<HelloServerData>(payload);
        }

        [Fact]
        public void ParseMessage_ThrowsForServerMessages()
        {
            var json = "{\"messageType\":\"HELLO_CLIENT\",\"data\":{\"sessions\":[]}}";
            Assert.Throws<JsonException>(() => json.ParseMessage());
        }

        [Fact]
        public void UncheckedParseMessage_ThrowsForMissingMessageType()
        {
            var json = "{\"data\":{}}";
            Assert.Throws<JsonException>(() => json.UncheckedParseMessage());
        }

        [Fact]
        public void UncheckedParseMessage_ThrowsForInvalidMessageType()
        {
            var json = "{\"messageType\":123,\"data\":{}}";
            Assert.Throws<JsonException>(() => json.UncheckedParseMessage());
        }

        [Fact]
        public void UncheckedParseMessage_ThrowsForUnknownMessageType()
        {
            var json = "{\"messageType\":\"NOT_A_TYPE\",\"data\":{}}";
            Assert.Throws<JsonException>(() => json.UncheckedParseMessage());
        }

        [Fact]
        public void UncheckedParseMessage_ThrowsForMissingData()
        {
            var json = "{\"messageType\":\"CONNECT\"}";
            Assert.Throws<JsonException>(() => json.UncheckedParseMessage());
        }

        [Fact]
        public void UncheckedParseMessage_ThrowsForNullPayload()
        {
            // ConnectData is required, so sending null should fail deserialization if configured or if it's a struct
            // Actually Deserialize<T> for a missing or null element might return null for reference types.
            var json = "{\"messageType\":\"CONNECT\",\"data\":null}";
            Assert.Throws<JsonException>(() => json.UncheckedParseMessage());
        }

        [Fact]
        public void UncheckedToMessage_CoversAllTypes()
        {
            // Verifying a few more types to ensure coverage of the switch
            Assert.Equal(MessageType.RECONNECT, new ReconnectData { PlayerId = Guid.NewGuid(), SessionId = Guid.NewGuid(), ReconnectToken = Guid.NewGuid() }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.CHARACTER_CHOSEN, new CharacterChosenData { Character = CharacterType.LUKAS }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.PAUSE_REQUEST, new PauseRequestData().UncheckedToMessage().Type);
            Assert.Equal(MessageType.POM_PLACEMENT, new PomPlacementData { Placements = new() }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.POM_MOVEMENT, new PomMovementData { Moves = new() }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.POM_FIGHT, new PomFightData { Attacks = new() }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.VICTORY, new VictoryData { PomomonArenaChampion = Guid.NewGuid(), WinReason = WinReason.ALL_ARENAS_CONTROLLED, PlayerStats = new(), RoundStats = new() }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.ERROR, new ErrorData { Reason = "test", Code = ErrorCode.TIMEOUT_ERROR }.UncheckedToMessage().Type);
            Assert.Equal(MessageType.INVALID_MESSAGE, new InvalidMessageData { InvalidMessage = "test" }.UncheckedToMessage().Type);
        }

        [Fact]
        public void ParseMessage_ThrowsForUnknownType()
        {
            var json = "{\"messageType\":\"UNKNOWN\",\"data\":{}}";
            Assert.Throws<JsonException>(() => json.ParseMessage());
        }

        [Fact]
        public void UncheckedParseMessage_SupportsAllServerMessages()
        {
            // Test parsing of some server-to-client messages (used in tests)
            var json = "{\"messageType\":\"CONNECTED\",\"data\":{\"playerId\":\"" + Guid.NewGuid() + "\",\"reconnectToken\":\"" + Guid.NewGuid() + "\"}}";
            var (type, payload) = json.UncheckedParseMessage();
            Assert.Equal(MessageType.CONNECTED, type);
            Assert.IsType<ConnectedData>(payload);

            json = "{\"messageType\":\"GAMESTATE\",\"data\":{\"players\":[],\"poms\":[],\"territory\":[]}}";
            (type, payload) = json.UncheckedParseMessage();
            Assert.Equal(MessageType.GAMESTATE, type);
            Assert.IsType<GameStateData>(payload);
        }
    }
}
