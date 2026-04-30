namespace PomomonServer.Network;

/// <summary>
/// Provides a mechanism to store and retrieve context-specific protocol data
/// across asynchronous calls, such as the current raw message being processed.
/// </summary>
public static class ProtocolContext
{
    /// <summary>
    /// Gets or sets the raw JSON string of the message currently being handled in the current async execution context.
    /// </summary>
    public static readonly AsyncLocal<string?> CurrentRawMessage = new();
}
