using PomomonServer.Models;

namespace PomomonServer.Network;

/// <summary>
/// Exception thrown when a client violates the communication protocol or attempts an illegal game action.
/// </summary>
public class ProtocolViolationException : Exception
{
    /// <summary>
    /// Gets the error code associated with this protocol violation.
    /// </summary>
    public ErrorCode ErrorCode { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ProtocolViolationException"/> class with a specific error code and an optional reason.
    /// </summary>
    /// <param name="errorCode">The machine-readable error code for the violation.</param>
    /// <param name="reason">An optional descriptive reason. If null, the default reason for the error code is used.</param>
    public ProtocolViolationException(ErrorCode errorCode, string? reason = null)
        : base(reason ?? errorCode.DefaultReason())
    {
        ErrorCode = errorCode;
    }
}
