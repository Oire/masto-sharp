using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 401 (Unauthorized): the access token is missing, expired or revoked.
/// Signing in again is the cure.
/// </summary>
public sealed class MastodonUnauthorizedException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonUnauthorizedException(string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.Unauthorized, error, errorDescription, rateLimit) { }
}
