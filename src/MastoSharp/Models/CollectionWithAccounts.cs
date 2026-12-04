namespace Oire.MastoSharp.Models;

/// <summary>
/// A collection with the accounts it features, as <see cref="Api.CollectionsApi.GetAsync"/> returns
/// it. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
/// </summary>
public sealed record CollectionWithAccounts {
    /// <summary>Gets the collection.</summary>
    public Collection Collection { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the collection's owner, first, and then the account of each of its items, in the
    /// items' order (an item's <see cref="CollectionItem.AccountId"/> is the account's
    /// <see cref="Account.Id"/>). Empty when the server sent none.
    /// </summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];
}
