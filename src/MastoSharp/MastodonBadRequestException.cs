using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 400 (Bad Request): a malformed or refused parameter, an empty search on
/// Mastodon 5.0, or a reaction to an announcement that does not take reactions.
/// </summary>
public sealed class MastodonBadRequestException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonBadRequestException(string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.BadRequest, error, errorDescription, rateLimit) { }
}
