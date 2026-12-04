namespace Oire.MastoSharp.Admin;

/// <summary>
/// The object a metrics key about a hashtag sends under its own name, such as
/// <c>"tag_servers": {"id": "802"}</c>.
/// </summary>
internal sealed record AdminMetricsTagBody(string Id);
