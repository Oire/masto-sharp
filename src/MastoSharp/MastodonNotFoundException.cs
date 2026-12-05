using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 404 (Not Found) or 410 (Gone): the item does not exist, or the account may
/// not see it (servers answer 404 for a post the user is not allowed to read). GoToSocial answers
/// 410 for a post that was deleted; <see cref="MastodonApiException.StatusCode"/> tells the two
/// apart.
/// </summary>
public sealed class MastodonNotFoundException: MastodonApiException {
    /// <summary>Initializes the exception from a 404 (Not Found) response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonNotFoundException(string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.NotFound, error, errorDescription, rateLimit) { }

    /// <summary>Initializes the exception from a 404 (Not Found) or 410 (Gone) response.</summary>
    /// <param name="statusCode">
    /// The response's status code: <see cref="HttpStatusCode.NotFound"/> or
    /// <see cref="HttpStatusCode.Gone"/>.
    /// </param>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="statusCode"/> is neither 404 nor 410.
    /// </exception>
    public MastodonNotFoundException(
        HttpStatusCode statusCode, string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(CheckStatus(statusCode), error, errorDescription, rateLimit) { }

    private static HttpStatusCode CheckStatus(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone
            ? statusCode
            : throw new ArgumentOutOfRangeException(
                nameof(statusCode), statusCode, "A not-found error is a 404 (Not Found) or a 410 (Gone).");
}
