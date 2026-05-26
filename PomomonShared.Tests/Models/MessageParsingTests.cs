using System.Text.Json;
using PomomonShared.Models;

namespace PomomonShared.Tests;

[Collection("NetworkRole")]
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

        // Act
        var json = message.ToJson();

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

    [Theory]
    [InlineData(NetworkRole.Server, @"{ ""messageType"": ""GAMESTATE"", ""data"": { ""players"": [], ""poms"": [], ""territory"": [] } }", "A Server")]
    [InlineData(NetworkRole.Client, @"{ ""messageType"": ""CONNECT"", ""data"": { ""sessionId"": ""00000000-0000-0000-0000-000000000000"", ""name"": ""test"", ""role"": ""PLAYER"" } }", "A Client")]
    public void ParseMessage_InvalidMessageForRole_ThrowsJsonException(NetworkRole role, string incomingJson, string expectedExceptionPrefix)
    {
        // Arrange
        var previousRole = MessageExtensions.Role;
        MessageExtensions.Role = role;

        try
        {
            // Act & Assert
            var exception = Assert.Throws<JsonException>(() => incomingJson.ParseMessage());
            Assert.Contains($"{expectedExceptionPrefix} is not allowed to receive messageType", exception.Message);
        }
        finally
        {
            MessageExtensions.Role = previousRole;
        }
    }
}

