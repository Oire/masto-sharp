namespace Oire.MastoSharp;

/// <summary>
/// No usable response came: the name did not resolve, the connection was refused or reset, TLS
/// failed, the body could not be read, or the request ran past
/// <see cref="MastodonClientOptions.RequestTimeout"/> (or past a caller
/// <see cref="HttpClient"/>'s own <see cref="HttpClient.Timeout"/>). The call may succeed later
/// (<see cref="MastodonException.IsTransient"/> is true). A cancellation the caller asked for is
/// never this exception: it stays an <see cref="OperationCanceledException"/>.
/// </summary>
public sealed class MastodonConnectionException: MastodonException {
    /// <summary>Initializes the exception with a message and the exception that caused it.</summary>
    /// <param name="message">What went wrong, in plain English for developers.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public MastodonConnectionException(string message, Exception? innerException)
        : base(message, innerException) { }

    /// <inheritdoc />
    public override bool IsTransient => true;
}
