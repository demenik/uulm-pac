using Microsoft.Extensions.Logging;

namespace PomomonServer.Tools;

/// <summary>
/// Provides a global, static logging interface that wraps <see cref="ILogger"/>.
/// This allows for easy logging from any part of the application without requiring dependency injection everywhere.
/// </summary>
public static class Log
{
    private static ILoggerFactory? _loggerFactory;
    private static ILogger? _generalLogger;

    /// <summary>
    /// Initializes the global logger with a logger factory.
    /// This should be called once during application startup.
    /// </summary>
    /// <param name="factory">The logger factory to use for creating loggers.</param>
    public static void Initialize(ILoggerFactory factory)
    {
        _loggerFactory = factory;
        _generalLogger = factory.CreateLogger("Global");
    }

    /// <summary>
    /// Logs an informational message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Info(string message) => _generalLogger?.LogInformation("{Message}", message);

    /// <summary>
    /// Logs a warning message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Warning(string message) => _generalLogger?.LogWarning("{Message}", message);

    /// <summary>
    /// Logs an error message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Error(string message) => _generalLogger?.LogError("{Message}", message);

    /// <summary>
    /// Logs an error message with an associated exception.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="exception">The exception to include in the log.</param>
    public static void Error(string message, Exception exception) => _generalLogger?.LogError(exception, "{Message}", message);

    /// <summary>
    /// Logs a debug message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Debug(string message) => _generalLogger?.LogDebug("{Message}", message);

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

    /// <summary>
    /// Begins a logical operation scope.
    /// </summary>
    /// <param name="state">The identifier for the scope.</param>
    /// <returns>An <see cref="IDisposable"/> that ends the scope when disposed.</returns>
    public static IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => _generalLogger?.BeginScope(state);

    /// <summary>
    /// Creates a logger for a specific category or class.
    /// </summary>
    /// <typeparam name="T">The class type to create a logger for.</typeparam>
    /// <returns>An <see cref="ILogger{T}"/> instance.</returns>
    public static ILogger<T>? ForContext<T>() => _loggerFactory?.CreateLogger<T>();
}
