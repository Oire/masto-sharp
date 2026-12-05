namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of creating or changing a collection (<c>{"collection": …}</c>), which the client
/// unwraps.
/// </summary>
internal sealed record WrappedCollection {
    /// <summary>Gets the collection.</summary>
    public Collection? Collection { get; init; }
}
