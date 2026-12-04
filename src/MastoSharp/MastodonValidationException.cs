using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered 422 (Unprocessable Entity): it refused the values sent, and
/// <see cref="Details"/> says which fields and why. Mastodon 5.0 also answers a failed
/// authentication with 422, where earlier versions answered 200.
/// </summary>
public sealed class MastodonValidationException: MastodonApiException {
    /// <summary>Initializes the exception from an error response.</summary>
    /// <param name="error">The body's <c>error</c>, or <see langword="null"/>.</param>
    /// <param name="errorDescription">The body's <c>error_description</c>, or <see langword="null"/>.</param>
    /// <param name="details">
    /// The body's <c>details</c>: each refused field with its reasons, or <see langword="null"/>
    /// for none.
    /// </param>
    /// <param name="rateLimit">The response's rate-limit headers, or <see langword="null"/>.</param>
    public MastodonValidationException(
        string? error, string? errorDescription,
        IReadOnlyDictionary<string, IReadOnlyList<ValidationErrorDetail>>? details, RateLimitStatus? rateLimit)
        : base(HttpStatusCode.UnprocessableEntity, error, errorDescription, rateLimit) =>
        Details = details ?? new Dictionary<string, IReadOnlyList<ValidationErrorDetail>>();

    /// <summary>
    /// Gets each refused field (by its wire name, such as <c>username</c>) with the reasons it was
    /// refused. Empty when the server sent no details.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<ValidationErrorDetail>> Details { get; }
}
