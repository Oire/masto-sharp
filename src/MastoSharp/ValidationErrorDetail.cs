namespace Oire.MastoSharp;

/// <summary>
/// One reason a field was refused, from the <c>details</c> of a 422 response
/// (<see cref="MastodonValidationException.Details"/>).
/// </summary>
public sealed record ValidationErrorDetail {
    /// <summary>
    /// Gets the machine-readable error code, such as <c>ERR_BLANK</c> or <c>ERR_TAKEN</c>, or
    /// <see langword="null"/> when the server sent none.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// Gets the server's description of the error, in the request's language, or
    /// <see langword="null"/> when the server sent none.
    /// </summary>
    public string? Description { get; init; }
}
