namespace Oire.MastoSharp.Servers;

/// <summary>A WebFinger answer (RFC 7033), of which detection reads the links.</summary>
internal sealed record WebFingerResult {
    public string Subject { get; init => field = value ?? string.Empty; } = string.Empty;

    public IReadOnlyList<WebFingerLink> Links { get; init => field = value ?? []; } = [];
}
