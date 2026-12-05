using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered with an HTTP error. A status with an exception of its own (400, 401, 403,
/// 404 and 410, 409, 422, 429 and 5xx) throws that subclass; any other non-success status throws
/// this class itself.
/// </summary>
public class MastodonApiException: MastodonException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="statusCode">The response's status code.</param>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonApiException(
        HttpStatusCode statusCode, string? error, string? errorDescription, RateLimitStatus? rateLimit)
        : base(FormatMessage(statusCode, error, errorDescription)) {
        StatusCode = statusCode;
        Error = error;
        ErrorDescription = errorDescription;
        RateLimit = rateLimit;
    }

    /// <summary>Gets the response's status code.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>
    /// Gets the body's <c>error</c>: on Mastodon a sentence in the request's language, on the
    /// OAuth endpoints a code such as <c>invalid_grant</c>. <see langword="null"/> when the body
    /// had none or was not JSON (a proxy's error page, for example).
    /// </summary>
    public string? Error { get; }

    /// <summary>
    /// Gets the body's <c>error_description</c>, which the OAuth endpoints send, or
    /// <see langword="null"/>.
    /// </summary>
    public string? ErrorDescription { get; }

    /// <summary>
    /// Gets the response's rate-limit headers, or <see langword="null"/> when it had none.
    /// </summary>
    public RateLimitStatus? RateLimit { get; }

    /// <inheritdoc />
    public override bool IsTransient => (int)StatusCode >= 500;

    private static string FormatMessage(HttpStatusCode statusCode, string? error, string? errorDescription) {
        var status = $"The server answered {(int)statusCode} ({statusCode})";

        return (error, errorDescription) switch {
            (null, null) => status + ".",
            (not null, null) => $"{status}: {error}",
            (null, not null) => $"{status}: {errorDescription}",
            _ => $"{status}: {error}: {errorDescription}",
        };
    }
}
