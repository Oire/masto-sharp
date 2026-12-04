using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 404 (Not Found): the item does not exist, or the account may not see it
/// (servers answer 404 for a post the user is not allowed to read).
/// </summary>
public sealed class MastodonNotFoundException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonNotFoundException(string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.NotFound, error, errorDescription, rateLimit) { }
}
