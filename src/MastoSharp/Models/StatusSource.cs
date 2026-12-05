namespace Oire.MastoSharp.Models;

/// <summary>
/// A status's source, as its author wrote it, for editing it
/// (<see cref="Api.StatusesApi.GetSourceAsync"/>). Mastodon 3.5
/// (<see cref="Servers.ServerFeature.Edit"/>).
/// </summary>
public sealed record StatusSource {
    /// <summary>Gets the status's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the status's text as it was written, plain text or the format of <see cref="ContentType"/>.</summary>
    public string Text { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the content warning as it was written, or an empty string when there is none.</summary>
    public string SpoilerText { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the format <see cref="Text"/> was written in, such as
    /// <see cref="StatusContentType.Markdown"/>, on servers that send one (glitch-soc, GoToSocial,
    /// Akkoma, Pleroma and others, <see cref="Servers.ServerFeature.PostFormats"/>); the default (a
    /// null value) when the server did not say, as Mastodon does not. Pass it to
    /// <see cref="Api.EditStatusParameters.ContentType"/>, so an edit keeps the format.
    /// </summary>
    public StatusContentType ContentType { get; init; }
}
