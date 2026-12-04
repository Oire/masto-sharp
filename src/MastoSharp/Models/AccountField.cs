namespace Oire.MastoSharp.Models;

/// <summary>A name and value pair on a profile (a profile field, or metadata).</summary>
public sealed record AccountField {
    /// <summary>Gets the field's name.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the field's value, as HTML from the server: untrusted, for the caller to sanitize.
    /// </summary>
    public string Value { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets when the server verified that the page at the value's address links back to the
    /// profile (with <c>rel="me"</c>), or <see langword="null"/> when the value is not a verified
    /// address.
    /// </summary>
    public DateTimeOffset? VerifiedAt { get; init; }
}
