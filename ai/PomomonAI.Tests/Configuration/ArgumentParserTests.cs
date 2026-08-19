using PomomonAI.Configuration;

namespace PomomonAI.Tests.Configuration;

[Collection("Environment")]
public class ArgumentParserTests : IDisposable
{
    public ArgumentParserTests()
    {
        ClearEnvVars();
    }

    public void Dispose()
    {
        ClearEnvVars();
    }

    private void ClearEnvVars()
    {
        Environment.SetEnvironmentVariable("SERVER_URL", null);
        Environment.SetEnvironmentVariable("NAME", null);
        Environment.SetEnvironmentVariable("COMPLEXITY_FACTOR", null);
    }

    [Theory]
    [InlineData(new string[] { "--url", "ws://test:1234", "--name", "CLI-KI", "--complexity", "7" }, "ws://test:1234", "CLI-KI", 7, false)]
    [InlineData(new string[] { "-u", "wss://test:1234", "-n", "CLI-KI-2", "-c", "3", "-r" }, "wss://test:1234", "CLI-KI-2", 3, true)]
    [InlineData(new string[] { "--random" }, "wss://pac-server.de:443", "KI-Team-04", 10, true)]
    [InlineData(new string[] { }, "wss://pac-server.de:443", "KI-Team-04", 10, false)] // Expected Defaults when no args and no env vars
    public void Parse_CliArgs_Success(
        string[] args,
        string expectedUrl,
        string expectedName,
        int expectedComplexity,
        bool expectedRandom
    )
    {
        // Act
        var config = ArgumentParser.Parse(args);

        // Assert
        Assert.Equal(expectedUrl, config.ServerUrl);
        Assert.Equal(expectedName, config.Name);
        Assert.Equal(expectedComplexity, config.ComplexityFactor);
        Assert.Equal(expectedRandom, config.RandomMode);
    }

    [Theory]
    [InlineData("ws://env:1234", "ENV-KI", "8", "true", "ws://env:1234", "ENV-KI", 8, true)]
    [InlineData("ws://env:1234", "ENV-KI", "invalid", "false", "ws://env:1234", "ENV-KI", 10, false)] // invalid complexity format falls back to default
    [InlineData("ws://env:1234", "ENV-KI", "8", "invalid", "ws://env:1234", "ENV-KI", 8, false)] // invalid bool format falls back to false
    public void Parse_EnvVars_Success(
        string envUrl,
        string envName,
        string envComplexity,
        string envRandom,
        string expectedUrl,
        string expectedName,
        int expectedComplexity,
        bool expectedRandom
    )
    {
        // Arrange
        Environment.SetEnvironmentVariable("SERVER_URL", envUrl);
        Environment.SetEnvironmentVariable("NAME", envName);
        Environment.SetEnvironmentVariable("COMPLEXITY_FACTOR", envComplexity);
        Environment.SetEnvironmentVariable("RANDOM_MODE", envRandom);

        // Act
        var config = ArgumentParser.Parse(Array.Empty<string>());

        // Assert
        Assert.Equal(expectedUrl, config.ServerUrl);
        Assert.Equal(expectedName, config.Name);
        Assert.Equal(expectedComplexity, config.ComplexityFactor);
        Assert.Equal(expectedRandom, config.RandomMode);
    }

    [Fact]
    public void Parse_CliOverridesEnvVars()
    {
        // Arrange
        Environment.SetEnvironmentVariable("SERVER_URL", "ws://env:1234");
        Environment.SetEnvironmentVariable("NAME", "ENV-KI");
        Environment.SetEnvironmentVariable("COMPLEXITY_FACTOR", "8");

        var args = new[] { "--url", "ws://cli:1234", "--name", "CLI-KI", "--complexity", "5" };

        // Act
        var config = ArgumentParser.Parse(args);

        // Assert
        Assert.Equal("ws://cli:1234", config.ServerUrl);
        Assert.Equal("CLI-KI", config.Name);
        Assert.Equal(5, config.ComplexityFactor);
    }

    [Fact]
    public void Parse_CliMissingValues_Ignored()
    {
        // Arrange
        var args1 = new[] { "--url" };
        var args2 = new[] { "--name" };
        var args3 = new[] { "--complexity" };

        // Act
        var config1 = ArgumentParser.Parse(args1);
        var config2 = ArgumentParser.Parse(args2);
        var config3 = ArgumentParser.Parse(args3);

        // Assert
        Assert.Equal("wss://pac-server.de:443", config1.ServerUrl);
        Assert.Equal("KI-Team-04", config2.Name);
        Assert.Equal(10, config3.ComplexityFactor);
    }

    [Fact]
    public void Parse_CliInvalidComplexityFormat_Ignored()
    {
        // Arrange
        var args = new[] { "--complexity", "invalid" };

        // Act
        var config = ArgumentParser.Parse(args);

        // Assert
        Assert.Equal(10, config.ComplexityFactor); // Keeps default
    }
}
