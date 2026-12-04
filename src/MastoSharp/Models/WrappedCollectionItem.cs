namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of adding an account to a collection (<c>{"collection_item": …}</c>), which the
/// client unwraps.
/// </summary>
internal sealed record WrappedCollectionItem {
    /// <summary>Gets the new item.</summary>
    public CollectionItem? CollectionItem { get; init; }
}
