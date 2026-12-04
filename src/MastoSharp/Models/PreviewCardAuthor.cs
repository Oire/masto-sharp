namespace Oire.MastoSharp.Models;

/// <summary>An author of the page a preview card shows. Mastodon 4.3.</summary>
public sealed record PreviewCardAuthor {
    /// <summary>Gets the author's name, or an empty string when the page names none.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the author's page, or an empty string when there is none.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the author's account on the fediverse, or <see langword="null"/> when the page names
    /// none.
    /// </summary>
    public Account? Account { get; init; }
}
