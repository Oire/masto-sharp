namespace Oire.MastoSharp.Servers;

/// <summary>
/// A link to a NodeInfo document: its schema (<c>http://nodeinfo.diaspora.software/ns/schema/2.1</c>)
/// and its address.
/// </summary>
internal sealed record NodeInfoLink {
    public string Rel { get; init => field = value ?? string.Empty; } = string.Empty;

    public string Href { get; init => field = value ?? string.Empty; } = string.Empty;
}
