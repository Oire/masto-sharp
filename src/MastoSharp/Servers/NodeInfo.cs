namespace Oire.MastoSharp.Servers;

/// <summary>A NodeInfo 2.0 or 2.1 document, of which detection reads only the software.</summary>
internal sealed record NodeInfo {
    public NodeInfoSoftware Software { get; init => field = value ?? new(); } = new();
}
