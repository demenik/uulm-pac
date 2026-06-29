using CommandLine;

namespace PomomonAI.Configuration;

/// <summary>
/// A utility class to parse environment variables and command line arguments into a <see cref="AIConfig"/>.
/// </summary>
public static class ArgumentParser
{
    /// <summary>
    /// Parses configuration from environment variables and command line arguments.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>A populated AIConfig object.</returns>
    public static AIConfig Parse(string[] args)
    {
        var config = new AIConfig();

        if (
            Environment.GetEnvironmentVariable("SERVER_URL") is string urlEnv
            && !string.IsNullOrWhiteSpace(urlEnv)
        )
            config.ServerUrl = urlEnv;

        if (
            Environment.GetEnvironmentVariable("NAME") is string nameEnv
            && !string.IsNullOrWhiteSpace(nameEnv)
        )
            config.Name = nameEnv;

        if (
            Environment.GetEnvironmentVariable("COMPLEXITY_FACTOR") is string compEnv
            && int.TryParse(compEnv, out int cEnv)
        )
            config.ComplexityFactor = cEnv;

        if (
            Environment.GetEnvironmentVariable("RANDOM_MODE") is string randEnv
            && bool.TryParse(randEnv, out bool rEnv)
        )
            config.RandomMode = rEnv;

        if (
            Environment.GetEnvironmentVariable("SESSION_ID") is string sessionEnv
            && Guid.TryParse(sessionEnv, out Guid sEnv)
        )
            config.SessionId = sEnv;

        if (
            Environment.GetEnvironmentVariable("WEIGHTS_FOLDER") is string weightsEnv
            && !string.IsNullOrWhiteSpace(weightsEnv)
        )
            config.WeightsFolder = weightsEnv;

        Parser.Default.ParseArguments(() => config, args).WithParsed(c => config = c);

        return config;
    }
}
