using CommandLine;

namespace PomomonAI.Configuration;

/// <summary>
/// A utility class to parse environment variables and command line arguments into a <see cref="KiConfig"/>.
/// </summary>
public static class ArgumentParser
{
    /// <summary>
    /// Parses configuration from environment variables and command line arguments.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>A populated KiConfig object.</returns>
    public static KiConfig Parse(string[] args)
    {
        var config = new KiConfig();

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

        Parser.Default.ParseArguments(() => config, args).WithParsed(c => config = c);

        return config;
    }
}
