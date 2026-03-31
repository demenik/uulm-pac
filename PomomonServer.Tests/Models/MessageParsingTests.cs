using System.Text.Encodings.Web;
using System.Text.Json;
using PomomonServer.Models;
using Xunit;

namespace PomomonServer.Tests
{
    public class MessageParsingTests
    {
        // ==========================
        // 1. Encoder Test (Outgoing)
        // ==========================

        [Fact]
        public void SerializeMessage_WithRelaxedEscaping_KeepsQuotesReadable()
        {
            // Arrange
            var data = new InvalidMessageData { InvalidMessage = "{\"messageType\":\"BROKEN\"}" };
            var message = data.ToMessage();

            var options = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            // Act
            var json = JsonSerializer.Serialize(message, options);

            // Assert
            Assert.Contains("\"invalidMessage\":\"{\\\"messageType\\\":\\\"BROKEN\\\"}\"", json);
        }

        // ==========================
        // 2. Parser Tests (Incoming)
        // ==========================

        [Fact]
        public void ParseMessage_ValidClientMessage_ReturnsCorrectTypeAndPayload()
        {
            // Arrange
            string incomingJson =
                @"
            {
                ""messageType"": ""POM_PLACEMENT"",
                ""data"": {
                    ""placements"": [
                        {
                            ""x"": 5,
                            ""y"": 7,
                            ""amount"": { ""FIRE"": 2, ""WATER"": 0, ""PLANT"": 0 }
                        }
                    ]
                }
            }";

            // Act
            var (type, payload) = incomingJson.ParseMessage();

            // Assert
            Assert.Equal(MessageType.POM_PLACEMENT, type);

            var placementData = Assert.IsType<PomPlacementData>(payload);

            Assert.Single(placementData.Placements);
            Assert.Equal(5, placementData.Placements[0].X);
            Assert.Equal(2, placementData.Placements[0].Amount.Fire);
        }

        [Fact]
        public void ParseMessage_MissingMessageType_ThrowsJsonException()
        {
            // Arrange
            string incomingJson =
                @"
            {
                ""data"": { ""someData"": 123 }
            }";

            // Act & Assert
            var exception = Assert.Throws<JsonException>(() => incomingJson.ParseMessage());
            Assert.Contains("Missing or invalid 'messageType' field", exception.Message);
        }

        [Fact]
        public void ParseMessage_UnknownMessageType_ThrowsJsonException()
        {
            // Arrange
            string incomingJson =
                @"
            {
                ""messageType"": ""POM_PLACEMNT_TYPO"",
                ""data"": { }
            }";

            // Act & Assert
            var exception = Assert.Throws<JsonException>(() => incomingJson.ParseMessage());
            Assert.Contains("Unknown messageType", exception.Message);
        }

        [Fact]
        public void ParseMessage_MissingDataField_ThrowsJsonException()
        {
            // Arrange
            string incomingJson =
                @"
            {
                ""messageType"": ""PAUSE_REQUEST""
            }";

            // Act & Assert
            var exception = Assert.Throws<JsonException>(() => incomingJson.ParseMessage());
            Assert.Contains("Missing 'data' field", exception.Message);
        }

        [Fact]
        public void ParseMessage_ServerOnlyMessageFromClient_ThrowsJsonException()
        {
            // Arrange
            string incomingJson =
                @"
            {
                ""messageType"": ""GAMESTATE"",
                ""data"": { ""players"": [], ""poms"": [], ""territory"": [] }
            }";

            // Act & Assert
            var exception = Assert.Throws<JsonException>(() => incomingJson.ParseMessage());
            Assert.Contains("Clients are not allowed to send messageType", exception.Message);
        }
    }
}
