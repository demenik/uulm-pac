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

        if (Environment.GetEnvironmentVariable("SERVER_URL") is string urlEnv)
            config.ServerUrl = urlEnv;
        if (Environment.GetEnvironmentVariable("NAME") is string nameEnv)
            config.Name = nameEnv;
        if (
            Environment.GetEnvironmentVariable("COMPLEXITY_FACTOR") is string compEnv
            && int.TryParse(compEnv, out int cEnv)
        )
            config.ComplexityFactor = cEnv;

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i].ToLower();
            if ((arg == "-u" || arg == "--url") && i + 1 < args.Length)
            {
                config.ServerUrl = args[++i];
            }
            else if ((arg == "-n" || arg == "--name") && i + 1 < args.Length)
            {
                config.Name = args[++i];
            }
            else if ((arg == "-c" || arg == "--complexity") && i + 1 < args.Length)
            {
                if (int.TryParse(args[++i], out int parsedComplexity))
                {
                    config.ComplexityFactor = parsedComplexity;
                }
            }
        }

        return config;
    }
}
