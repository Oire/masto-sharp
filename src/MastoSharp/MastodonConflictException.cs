using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 409 (Conflict), as the markers endpoint does when two clients save a
/// marker at once.
/// </summary>
public sealed class MastodonConflictException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonConflictException(string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.Conflict, error, errorDescription, rateLimit) { }
}
