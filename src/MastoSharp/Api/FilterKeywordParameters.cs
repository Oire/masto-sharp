namespace Oire.MastoSharp.Api;

/// <summary>
/// A keyword of a filter, in <see cref="FilterParameters.Keywords"/>: a new one to add (no
/// <see cref="Id"/>), an existing one to change (its <see cref="Id"/>, and the members to change),
/// or an existing one to remove (its <see cref="Id"/>, with <see cref="Destroy"/>). A member left
/// <see langword="null"/> is not sent.
/// </summary>
public sealed record FilterKeywordParameters {
    /// <summary>
    /// Gets the ID of an existing keyword of the filter to change or remove (<c>id</c>), or
    /// <see langword="null"/> (the default) to add a new one. A new filter's keywords have none.
    /// </summary>
    public string? Id { get; init; }

    /// <summary>
    /// Gets the word or phrase (<c>keyword</c>), which a new keyword needs, or
    /// <see langword="null"/> (the default) to keep an existing keyword's.
    /// </summary>
    public string? Keyword { get; init; }

    /// <summary>
    /// Gets whether the keyword matches only whole words (<c>whole_word</c>), or
    /// <see langword="null"/> (the default) to leave it to the server, which matches whole words
    /// for a new keyword on Mastodon, or to keep an existing keyword's setting.
    /// </summary>
    public bool? WholeWord { get; init; }

    /// <summary>
    /// Gets whether the existing keyword <see cref="Id"/> names is removed from the filter
    /// (<c>_destroy</c>); <see langword="false"/> by default. Only for
    /// <see cref="FiltersApi.UpdateAsync"/>.
    /// </summary>
    public bool Destroy { get; init; }

    internal FilterKeywordBody ToBody() => Destroy
        ? new() { Id = Id, Destroy = true }
        : new() { Id = Id, Keyword = Keyword, WholeWord = WholeWord };
}
