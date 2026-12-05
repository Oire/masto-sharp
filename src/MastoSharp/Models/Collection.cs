namespace Oire.MastoSharp.Models;

/// <summary>
/// A collection: a named group of accounts a user recommends others follow, shown on the user's
/// profile. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>). The accounts themselves
/// come with <see cref="Api.CollectionsApi.GetAsync"/> (<see cref="CollectionWithAccounts"/>); here,
/// each <see cref="CollectionItem"/> holds an account's ID.
/// </summary>
public sealed record Collection {
    /// <summary>Gets the collection's ID: a string, not always a number.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the ID of the account that curates the collection.</summary>
    public string AccountId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the collection's ActivityPub identifier, which federation uses.</summary>
    public string Uri { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the collection's web page, or <see langword="null"/> when there is none.
    /// A status whose text links to this address carries the collection in
    /// <see cref="Status.TaggedCollections"/>.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>Gets the collection's name.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the collection's description, or <see langword="null"/> when it has none. A collection
    /// from another server has it as HTML: untrusted, for the caller to sanitize; Mastodon sends a
    /// local one's as its author wrote it.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the collection's main language, as an ISO 639 code such as <c>en</c>, or
    /// <see langword="null"/> when it is not known.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets whether the collection was created on this server; <see langword="false"/> for one
    /// from another server.
    /// </summary>
    public bool Local { get; init; }

    /// <summary>Gets whether the collection is marked as having sensitive content.</summary>
    public bool Sensitive { get; init; }

    /// <summary>
    /// Gets whether the collection shows on its owner's profile, in search and in recommendations.
    /// One that does not is unlisted: still reachable by its address.
    /// </summary>
    public bool Discoverable { get; init; }

    /// <summary>
    /// Gets the hashtag that describes the collection, or <see langword="null"/> when it has none.
    /// </summary>
    public ShallowTag? Tag { get; init; }

    /// <summary>Gets when the collection was created.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets when the collection was last changed.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Gets how many items the collection has, as the server counts them for the user who asked
    /// (see <see cref="Items"/>).
    /// </summary>
    public int ItemCount { get; init; }

    /// <summary>
    /// Gets the collection's items. Mastodon sends its owner the pending and accepted ones, and
    /// everyone else only the accepted ones, leaving out accounts the user blocks. Empty when
    /// there are none.
    /// </summary>
    public IReadOnlyList<CollectionItem> Items { get; init => field = value ?? []; } = [];
}
