namespace Oire.MastoSharp.Models;

/// <summary>
/// One account in a <see cref="Collection"/>, with whether it has agreed to be featured. Mastodon
/// 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
/// </summary>
public sealed record CollectionItem {
    /// <summary>
    /// Gets the item's ID: a string, not always a number. It is not the account's ID;
    /// <see cref="Api.CollectionsApi.RemoveItemAsync"/> and <see cref="Api.CollectionsApi.RevokeAsync"/>
    /// take it.
    /// </summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the ID of the account the item features, or <see langword="null"/> when the server
    /// leaves it out: Mastodon sends it only for a <see cref="CollectionItemState.Pending"/> or
    /// <see cref="CollectionItemState.Accepted"/> item.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>Gets whether the account has agreed to be featured.</summary>
    public CollectionItemState State { get; init; }

    /// <summary>Gets when the account was added to the collection.</summary>
    public DateTimeOffset CreatedAt { get; init; }
}
