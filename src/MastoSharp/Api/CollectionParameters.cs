namespace Oire.MastoSharp.Api;

/// <summary>
/// A collection's name and settings, for <see cref="CollectionsApi.CreateAsync"/> and
/// <see cref="CollectionsApi.UpdateAsync"/>. A member left <see langword="null"/> is not sent: a
/// new collection gets the server's default, and a collection being changed keeps what it has. A
/// new collection needs a <see cref="Name"/>, <see cref="Sensitive"/> and
/// <see cref="Discoverable"/>, since Mastodon 5.0 refuses one without either setting.
/// </summary>
/// <remarks>
/// Nothing here is checked against a length: the server's limits are in the instance document
/// (<see cref="Models.InstanceConfiguration.Collections"/>, Mastodon 5.0; 40 characters for the
/// name and 100 for the description on Mastodon 4.6), and a value over them is a
/// <see cref="MastodonValidationException"/> naming the field.
/// </remarks>
public sealed record CollectionParameters {
    /// <summary>
    /// Gets the collection's name (<c>name</c>), or <see langword="null"/> (the default) to keep a
    /// changed collection's. A new collection needs one.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the collection's description (<c>description</c>), as plain text, or
    /// <see langword="null"/> (the default) for none, or to keep a changed collection's.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the collection's main language (<c>language</c>), as an ISO 639 code such as
    /// <c>en</c>, or <see langword="null"/> (the default) for none, or to keep a changed
    /// collection's.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the hashtag that describes the collection (<c>tag_name</c>), with or without its
    /// <c>#</c>, or <see langword="null"/> (the default) for none, or to keep a changed
    /// collection's.
    /// </summary>
    /// <remarks>
    /// The library cannot remove a collection's hashtag: Mastodon removes it only for a JSON
    /// <c>null</c>, which the library never sends, and answers an empty string with a
    /// <see cref="MastodonValidationException"/>. A later version may add a way.
    /// </remarks>
    public string? TagName { get; init; }

    /// <summary>
    /// Gets whether the collection is marked as having sensitive content (<c>sensitive</c>), or
    /// <see langword="null"/> (the default) to keep a changed collection's. A new collection needs
    /// it: Mastodon 5.0 answers 422 without it, so <see cref="CollectionsApi.CreateAsync"/> refuses
    /// a <see langword="null"/> before sending anything.
    /// </summary>
    public bool? Sensitive { get; init; }

    /// <summary>
    /// Gets whether the collection shows on the user's profile, in search and in recommendations
    /// (<c>discoverable</c>), or <see langword="null"/> (the default) to keep a changed
    /// collection's. One that does not is unlisted: still reachable by its address. A new
    /// collection needs it: Mastodon 5.0 answers 422 without it, so
    /// <see cref="CollectionsApi.CreateAsync"/> refuses a <see langword="null"/> before sending
    /// anything.
    /// </summary>
    public bool? Discoverable { get; init; }

    /// <summary>
    /// Gets the IDs of the accounts a new collection features from the start (<c>account_ids</c>),
    /// or <see langword="null"/> (the default) for none. Each must allow being featured
    /// (<see cref="Models.Account.FeatureApproval"/>). Only <see cref="CollectionsApi.CreateAsync"/>
    /// takes them; a collection's accounts change through <see cref="CollectionsApi.AddAccountAsync"/>
    /// and <see cref="CollectionsApi.RemoveItemAsync"/>.
    /// </summary>
    public IReadOnlyList<string>? AccountIds { get; init; }

    internal void Validate(bool isNew, string paramName) {
        if (isNew ? string.IsNullOrWhiteSpace(Name) : Name is not null && string.IsNullOrWhiteSpace(Name)) {
            throw new ArgumentException("A collection needs a name.", paramName);
        }

        // Mastodon 5.0 answers 422 to a new collection without either setting.
        if (isNew && Sensitive is null) {
            throw new ArgumentException(
                "A new collection needs Sensitive set to true or false; the server refuses one without it.",
                paramName);
        }

        if (isNew && Discoverable is null) {
            throw new ArgumentException(
                "A new collection needs Discoverable set to true or false; the server refuses one without it.",
                paramName);
        }

        if (!isNew && AccountIds is not null) {
            throw new ArgumentException(
                "A collection's accounts change through AddAccountAsync and RemoveItemAsync, not UpdateAsync.",
                paramName);
        }

        if (AccountIds is not null && AccountIds.Any(string.IsNullOrEmpty)) {
            throw new ArgumentException("An account ID is null or empty.", paramName);
        }

        if (!isNew && Name is null && Description is null && Language is null && TagName is null
            && Sensitive is null && Discoverable is null) {
            throw new ArgumentException("The collection parameters change nothing.", paramName);
        }
    }

    internal CollectionBody ToBody() => new() {
        Name = Name,
        Description = Description,
        Language = Language,
        TagName = TagName,
        Sensitive = Sensitive,
        Discoverable = Discoverable,
        AccountIds = AccountIds is { Count: > 0 } ? AccountIds : null,
    };
}
