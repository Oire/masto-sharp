namespace Oire.MastoSharp.Http;

/// <summary>
/// The body of an error response: <c>{"error", "error_description", "details"}</c>, the last only
/// on a 422, keyed by the refused field's wire name. The collection methods' 422 nests this
/// object in an outer <c>error</c>, which <c>MastodonHttp</c> unwraps before reading it.
/// </summary>
internal sealed record ErrorResponse {
    public string? Error { get; init; }

    public string? ErrorDescription { get; init; }

    public Dictionary<string, ValidationErrorDetail[]>? Details { get; init; }
}
