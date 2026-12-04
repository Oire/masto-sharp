using System.Globalization;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A streaming socket could not be opened: the server refused the WebSocket handshake, or did not
/// answer. A <see cref="StreamingConnection"/> reports it in a <see cref="DisconnectedEvent"/> and
/// tries again, except for a 401, which ends it with a <see cref="MastodonUnauthorizedException"/>.
/// </summary>
public sealed class StreamingConnectException: MastodonException {
    /// <summary>Initializes the exception.</summary>
    /// <param name="statusCode">
    /// The handshake's HTTP status, or <see langword="null"/> when the server did not answer.
    /// </param>
    /// <param name="innerException">What failed, or <see langword="null"/>.</param>
    public StreamingConnectException(int? statusCode, Exception? innerException)
        : base(FormatMessage(statusCode), innerException) => StatusCode = statusCode;

    /// <summary>
    /// Gets the handshake's HTTP status (such as 401 for a refused token), or
    /// <see langword="null"/> when the server did not answer.
    /// </summary>
    public int? StatusCode { get; }

    /// <summary>
    /// Gets whether trying again may succeed: true when the server did not answer, answered 429 or
    /// a server error.
    /// </summary>
    public override bool IsTransient => StatusCode is null or 429 or >= 500;

    private static string FormatMessage(int? statusCode) => statusCode is { } status
        ? string.Create(
            CultureInfo.InvariantCulture, $"The streaming server refused the WebSocket handshake with {status}.")
        : "The streaming socket could not be opened.";
}
