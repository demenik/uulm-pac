using PomomonAI.Configuration;

namespace PomomonAI.Tests.Configuration;

public class AIConfigTests
{
    [Theory]
    [InlineData("ws://localhost:1992", "Test-KI", 5, true)]
    [InlineData("wss://pac-server.de:443", "Test-KI", 10, true)]
    [InlineData("", "Test-KI", 5, false)] // Missing URL
    [InlineData("   ", "Test-KI", 5, false)] // Whitespace URL
    [InlineData("invalid-url", "Test-KI", 5, false)] // Invalid URL format
    [InlineData("ws://localhost:1992", "", 5, false)] // Missing Name
    [InlineData("ws://localhost:1992", "  ", 5, false)] // Whitespace Name
    [InlineData("ws://localhost:1992", "Test-KI", 0, false)] // Complexity too low
    [InlineData("ws://localhost:1992", "Test-KI", -5, false)] // Complexity negative
    [InlineData("ws://localhost:1992", "Test-KI", 11, false)] // Complexity too high
    public void Validate_Theory(string url, string name, int complexity, bool expectedValid)
    {
        // Arrange
        var config = new AIConfig
        {
            ServerUrl = url,
            Name = name,
            ComplexityFactor = complexity
        };

        // Act
        bool isValid = config.Validate(out string errorMessage);

        // Assert
        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.NotEmpty(errorMessage);
            Assert.Contains("Missing or invalid parameters", errorMessage);
        }
        else
        {
            Assert.Empty(errorMessage);
        }
    }
}
