namespace Oire.MastoSharp.Admin;

/// <summary>
/// The object a metrics key about another server sends under its own name, such as
/// <c>"instance_accounts": {"domain": "example.org"}</c>.
/// </summary>
internal sealed record AdminMetricsDomainBody(string Domain);
