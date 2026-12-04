namespace Oire.MastoSharp.Servers;

/// <summary>
/// A link in a WebFinger answer, or in a JSON host-meta document: its relation, its media type, and
/// its address or address template.
/// </summary>
internal sealed record WebFingerLink {
    public string Rel { get; init => field = value ?? string.Empty; } = string.Empty;

    public string? Type { get; init; }

    public string? Href { get; init; }

    public string? Template { get; init; }
}
