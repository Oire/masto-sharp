namespace Oire.MastoSharp.Models;

/// <summary>
/// A hashtag: one used in a status (where the server sends only <see cref="Name"/> and
/// <see cref="Url"/>), or one the tag methods return, with its use and the user's relation to it.
/// </summary>
public sealed record Tag {
    /// <summary>
    /// Gets the hashtag's ID on the server, or <see langword="null"/> when the server sent none
    /// (in a status, and before Mastodon 4.3.1).
    /// </summary>
    public string? Id { get; init; }

    /// <summary>Gets the hashtag, without the <c>#</c>.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the hashtag's page on the server.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the hashtag's use for each recent day (usually the past week), newest first. Empty
    /// when the server sent none.
    /// </summary>
    public IReadOnlyList<TagHistory> History { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether the user follows the hashtag, or <see langword="null"/> when the server did
    /// not say (there is no signed-in user, or the tag came in a status).
    /// </summary>
    public bool? Following { get; init; }

    /// <summary>
    /// Gets whether the user features the hashtag on their profile, or <see langword="null"/>
    /// when the server did not say. Mastodon 4.4.
    /// </summary>
    public bool? Featuring { get; init; }
}
