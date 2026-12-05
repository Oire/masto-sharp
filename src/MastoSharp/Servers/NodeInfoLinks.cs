namespace Oire.MastoSharp.Servers;

/// <summary>The <c>/.well-known/nodeinfo</c> document: links to the NodeInfo documents a server serves.</summary>
internal sealed record NodeInfoLinks {
    public IReadOnlyList<NodeInfoLink> Links { get; init => field = value ?? []; } = [];
}
