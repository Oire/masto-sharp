namespace Oire.MastoSharp.Models;

/// <summary>
/// A preview of a link in a status, from the page's own metadata. Empty strings stand for what
/// the page did not give. A plain record, not sealed, so that a trending link
/// (<see cref="TrendsLink"/>) can add its history.
/// </summary>
public record PreviewCard {
    /// <summary>Gets the address of the linked page.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the page's title.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the page's description.</summary>
    public string Description { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the kind of card.</summary>
    public PreviewCardType Type { get; init; }

    /// <summary>
    /// Gets the page's authors, with their fediverse accounts where the page names them. Empty
    /// when it names none, and before Mastodon 4.3.
    /// </summary>
    public IReadOnlyList<PreviewCardAuthor> Authors { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the page's author. Deprecated since Mastodon 4.3, which gives
    /// <see cref="Authors"/> instead.
    /// </summary>
    public string AuthorName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the page's author. Deprecated since Mastodon 4.3, which gives
    /// <see cref="Authors"/> instead.
    /// </summary>
    public string AuthorUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the name of the site that published the page.</summary>
    public string ProviderName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the site that published the page.</summary>
    public string ProviderUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets HTML that embeds the content (a video player, say), as the server sent it: untrusted,
    /// for the caller to sanitize.
    /// </summary>
    public string Html { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the width of the preview, in pixels.</summary>
    public int Width { get; init; }

    /// <summary>Gets the height of the preview, in pixels.</summary>
    public int Height { get; init; }

    /// <summary>Gets the address of the preview's image, or <see langword="null"/> when there is none.</summary>
    public string? Image { get; init; }

    /// <summary>Gets the address of a photo to embed, used for photos in place of <see cref="Html"/>.</summary>
    public string EmbedUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets a BlurHash of the image, from which a client can draw a blurred placeholder, or
    /// <see langword="null"/> when there is none.
    /// </summary>
    public string? Blurhash { get; init; }

    /// <summary>
    /// Gets whether the page claims to be written by the user while its domain is not among the
    /// user's attribution domains, or <see langword="null"/> when the server did not say.
    /// Mastodon 4.6.
    /// </summary>
    public bool? MissingAttribution { get; init; }

    /// <summary>
    /// Gets when the page was published, or <see langword="null"/> when the server does not know.
    /// </summary>
    public DateTimeOffset? PublishedAt { get; init; }
}
