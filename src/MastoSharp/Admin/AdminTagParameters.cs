namespace Oire.MastoSharp.Admin;

/// <summary>
/// What to change in a hashtag, for <see cref="AdminTagsApi.UpdateAsync"/>. A member left
/// <see langword="null"/> is not sent, and the hashtag keeps what it had.
/// </summary>
public sealed record AdminTagParameters {
    /// <summary>
    /// Gets how the hashtag is displayed (<c>display_name</c>), which may differ from its name
    /// only in letter case, or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// Gets whether the hashtag may be listed in the profile directory and suggestions
    /// (<c>listable</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public bool? Listable { get; init; }

    /// <summary>
    /// Gets whether the hashtag may trend (<c>trendable</c>), or <see langword="null"/> (the
    /// default) to leave it.
    /// </summary>
    public bool? Trendable { get; init; }

    /// <summary>
    /// Gets whether the hashtag links in posts and can be searched for (<c>usable</c>), or
    /// <see langword="null"/> (the default) to leave it.
    /// </summary>
    public bool? Usable { get; init; }

    internal AdminTagBody ToBody() => new() {
        DisplayName = DisplayName,
        Listable = Listable,
        Trendable = Trendable,
        Usable = Usable,
    };
}
