using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 429 (Too Many Requests). The library does not wait and retry:
/// <see cref="RetryAfter"/> says how long the caller should.
/// </summary>
public sealed class MastodonRateLimitException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    /// <param name="retryAfter">How long to wait before trying again, or <see langword="null"/>.</param>
    public MastodonRateLimitException(
        string? error, string? errorDescription, RateLimitStatus? rateLimit, TimeSpan? retryAfter)
        : base(HttpStatusCode.TooManyRequests, error, errorDescription, rateLimit) =>
        RetryAfter = retryAfter;

    /// <summary>
    /// Gets how long to wait before trying again: the response's <c>Retry-After</c> (in seconds or
    /// as a date) when it has one, else the time until <c>X-RateLimit-Reset</c>; never negative.
    /// <see langword="null"/> when the response had neither header.
    /// </summary>
    public TimeSpan? RetryAfter { get; }

    /// <inheritdoc />
    public override bool IsTransient => true;
}
