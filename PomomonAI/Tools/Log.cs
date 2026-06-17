namespace PomomonAI.Tools;

/// <summary>
/// Provides a global, static logging interface tailored for the AI client.
/// Acts as a drop-in replacement for the Server's Log class without requiring external NuGet packages.
/// </summary>
public static class Log
{
    /// <summary>
    /// Logs an informational message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Info(string message)
    {
        Console.WriteLine(message);
    }

    /// <summary>
    /// Logs a warning message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Warning(string message)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    /// <summary>
    /// Logs an error message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Error(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    /// <summary>
    /// Logs an error message with an associated exception.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="exception">The exception to include in the log.</param>
    public static void Error(string message, Exception exception)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"{message}\n{exception}");
        Console.ResetColor();
    }

    /// <summary>
    /// Logs a debug message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Debug(string message)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    /// <summary>
    /// Truncates a JSON payload for logging purposes.
    /// </summary>
    /// <param name="json">The JSON string to truncate.</param>
    /// <param name="maxLength">The maximum length before truncation.</param>
    /// <returns>The truncated string.</returns>
    public static string TrimPayload(string? json, int maxLength = 250)
    {
        if (string.IsNullOrEmpty(json))
            return string.Empty;
        return json.Length <= maxLength ? json : json[..maxLength] + "... [TRUNCATED]";
    }
}
