using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 403 (Forbidden): the token lacks the scope the call needs, or the account
/// may not do what it asked.
/// </summary>
public sealed class MastodonForbiddenException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonForbiddenException(string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.Forbidden, error, errorDescription, rateLimit) { }
}
