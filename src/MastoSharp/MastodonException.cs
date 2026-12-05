namespace Oire.MastoSharp;

/// <summary>
/// The base of every exception the library throws for a failed call. The library never retries
/// and never waits out a rate limit: a caller's retry policy decides from
/// <see cref="IsTransient"/> (and <see cref="MastodonRateLimitException.RetryAfter"/>).
/// </summary>
public class MastodonException: Exception {
    /// <summary>Initializes the exception with a message.</summary>
    /// <param name="message">What went wrong, in plain English for developers.</param>
    public MastodonException(string message) : base(message) { }

    /// <summary>Initializes the exception with a message and the exception that caused it.</summary>
    /// <param name="message">What went wrong, in plain English for developers.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public MastodonException(string message, Exception? innerException) : base(message, innerException) { }

    /// <summary>
    /// Gets whether the same call may succeed if tried again later: true for server errors (5xx),
    /// rate limits (429) and connection failures, false otherwise.
    /// </summary>
    public virtual bool IsTransient => false;
}
