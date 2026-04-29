namespace PomomonServer.Network;

/// <summary>
/// Exception thrown when a client sends a message that is syntactically malformed,
/// non-standard, or otherwise invalid in the current context.
/// This results in an INVALID_MESSAGE response being sent to the client.
/// </summary>
public class InvalidMessageException : Exception
{
    private readonly string? _invalidMessage;

    /// <summary>
    /// Gets the original faulty message string.
    /// If not explicitly provided, it attempts to retrieve it from <see cref="ProtocolContext"/>.
    /// </summary>
    public string InvalidMessage =>
        _invalidMessage
        ?? ProtocolContext.CurrentRawMessage.Value
        ?? "Unknown or malformed message";

    /// <summary>
    /// Initializes a new instance of the <see cref="InvalidMessageException"/> class with an optional raw message string.
    /// </summary>
    /// <param name="invalidMessage">The original faulty message string.</param>
    /// <param name="reason">An optional descriptive reason for the failure.</param>
    public InvalidMessageException(string? invalidMessage = null, string? reason = null)
        : base(reason ?? "The provided message is invalid or not allowed in the current state.")
    {
        _invalidMessage = invalidMessage;
    }
}
