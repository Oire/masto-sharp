namespace Oire.MastoSharp.Models;

/// <summary>
/// A status translated by the server (<see cref="Api.StatusesApi.TranslateAsync"/>). Mastodon 4.0
/// (<see cref="Servers.ServerFeature.Translation"/>).
/// </summary>
/// <remarks>
/// <see cref="Content"/> is HTML as the server sent it: untrusted, for the caller to sanitize.
/// </remarks>
public sealed record StatusTranslation {
    /// <summary>Gets the translated text, as HTML.</summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the translated content warning, or an empty string when there is none. Mastodon 4.2.
    /// </summary>
    public string SpoilerText { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the translated poll options, or <see langword="null"/> when the status has no poll.
    /// Mastodon 4.2.
    /// </summary>
    public StatusTranslationPoll? Poll { get; init; }

    /// <summary>
    /// Gets the translated media descriptions. Empty when the status has no media. Mastodon 4.2.
    /// </summary>
    public IReadOnlyList<StatusTranslationAttachment> MediaAttachments { get; init => field = value ?? []; } = [];

    /// <summary>Gets the language the status was translated into, as an ISO 639 code.</summary>
    public string Language { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the language the server found the status written in, as an ISO 639 code.
    /// </summary>
    public string DetectedSourceLanguage { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the name of the translation service, such as <c>DeepL.com</c>, to credit it.</summary>
    public string Provider { get; init => field = value ?? string.Empty; } = string.Empty;
}
