using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered with a server error (5xx), its own or a proxy's in front of it. The call
/// may succeed later (<see cref="MastodonException.IsTransient"/> is true).
/// </summary>
public sealed class MastodonServerException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="statusCode">The response's status code, from 500 to 599.</param>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonServerException(
        HttpStatusCode statusCode, string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(statusCode, error, errorDescription, rateLimit) { }
}
