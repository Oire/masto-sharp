namespace Oire.MastoSharp.Models;

/// <summary>
/// One revision of a status, as <see cref="Api.StatusesApi.GetHistoryAsync"/> lists them: the
/// first version, each edit and the current one. Mastodon 3.5
/// (<see cref="Servers.ServerFeature.Edit"/>).
/// </summary>
/// <remarks>
/// <see cref="Content"/> is HTML as the server sent it: untrusted, for the caller to sanitize.
/// </remarks>
public sealed record StatusEdit {
    /// <summary>Gets the status's text at this revision, as HTML.</summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the content warning at this revision, or an empty string when there was none.</summary>
    public string SpoilerText { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the status's media was marked sensitive at this revision.</summary>
    public bool Sensitive { get; init; }

    /// <summary>Gets when this revision was published.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets the account that published this revision.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the poll's options at this revision, or <see langword="null"/> when the status had no
    /// poll. Edits that changed the options are collapsed into one, since changing them resets
    /// the poll.
    /// </summary>
    public StatusEditPoll? Poll { get; init; }

    /// <summary>Gets the media at this revision. Empty when there was none.</summary>
    public IReadOnlyList<MediaAttachment> MediaAttachments { get; init => field = value ?? []; } = [];

    /// <summary>Gets the custom emoji used in this revision. Empty when there were none.</summary>
    public IReadOnlyList<CustomEmoji> Emojis { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the status quoted at this revision, or <see langword="null"/> when there was none.
    /// Mastodon 4.4 (<see cref="Servers.ServerFeature.QuotesRead"/>).
    /// </summary>
    public Quote? Quote { get; init; }
}
