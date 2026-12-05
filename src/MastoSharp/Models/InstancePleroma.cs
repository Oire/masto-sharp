namespace Oire.MastoSharp.Models;

/// <summary>Akkoma's and Pleroma's extension of the instance document (<c>pleroma</c>).</summary>
public sealed record InstancePleroma {
    /// <summary>Gets what the server says about itself.</summary>
    public InstancePleromaMetadata Metadata { get; init => field = value ?? new(); } = new();
}
