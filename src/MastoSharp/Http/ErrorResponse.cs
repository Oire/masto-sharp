namespace Oire.MastoSharp.Http;

/// <summary>
/// The body of an error response: <c>{"error", "error_description", "details"}</c>, the last only
/// on a 422, keyed by the refused field's wire name.
/// </summary>
internal sealed record ErrorResponse {
    public string? Error { get; init; }

    public string? ErrorDescription { get; init; }

    public Dictionary<string, ValidationErrorDetail[]>? Details { get; init; }
}
