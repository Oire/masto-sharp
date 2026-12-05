namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of an account's collections (<c>{"collections": […]}</c>), which the client unwraps.
/// </summary>
internal sealed record WrappedCollections {
    /// <summary>Gets the collections; empty when the server sent none.</summary>
    public IReadOnlyList<Collection> Collections { get; init => field = value ?? []; } = [];
}
