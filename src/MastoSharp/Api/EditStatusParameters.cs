using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The new version of a status, for <see cref="StatusesApi.EditAsync"/>. Mastodon 3.5
/// (<see cref="Servers.ServerFeature.Edit"/>).
/// </summary>
/// <remarks>
/// An edit replaces the status rather than patching it: Mastodon takes what is left out as
/// removed. Its text, content warning, media and poll must all be given again, even those that do
/// not change; <see cref="StatusesApi.GetSourceAsync"/> gives the text and content warning as
/// they were written, and the status itself its media IDs. Media and a poll exclude each other.
/// A status's visibility, the status it replies to and the status it quotes cannot be edited.
/// The edit needs <see cref="Text"/>, <see cref="MediaIds"/> or a <see cref="Poll"/> unless the
/// status quotes another, which it keeps; the client cannot tell, so the server judges an edit
/// with none of them.
/// </remarks>
public sealed record EditStatusParameters {
    /// <summary>
    /// Gets the status's new text (<c>status</c>), plain text unless <see cref="ContentType"/> says
    /// otherwise. May be <see langword="null"/> when there is media or a poll, or when the status
    /// quotes another.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Gets the content warning (<c>spoiler_text</c>), or <see langword="null"/> (the default) for
    /// none. Always sent, an empty string for none, so an edit can remove a content warning.
    /// </summary>
    public string? SpoilerText { get; init; }

    /// <summary>
    /// Gets whether the status's media is marked sensitive (<c>sensitive</c>). Always sent, so an
    /// edit can unmark it. Mastodon also marks a status with a content warning sensitive.
    /// </summary>
    public bool Sensitive { get; init; }

    /// <summary>
    /// Gets the status's language, an ISO 639 code such as <c>en</c> (<c>language</c>), or
    /// <see langword="null"/> (the default) to keep the language it has. Mastodon 4.0.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the IDs of the media the status keeps or gains (<c>media_ids</c>), in order: the
    /// attached media to keep and new uploads alike. Empty by default, which removes every
    /// attachment. Always sent. Cannot be combined with <see cref="Poll"/>.
    /// </summary>
    public IReadOnlyList<string> MediaIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets changes to the description or focal point of media in <see cref="MediaIds"/>
    /// (<c>media_attributes</c>), the one way to change media already attached to a status. Empty
    /// by default. <see cref="MastodonClientOptions.RequireMediaDescriptions"/> refuses an empty
    /// description here, as it does on upload.
    /// </summary>
    public IReadOnlyList<MediaAttributeParameters> MediaAttributes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the poll (<c>poll</c>), or <see langword="null"/> (the default) for none, which removes
    /// a poll the status had. Changing its options or <see cref="PollParameters.Multiple"/> resets
    /// its votes. Cannot be combined with <see cref="MediaIds"/>.
    /// </summary>
    public PollParameters? Poll { get; init; }

    /// <summary>
    /// Gets who may quote the status from now on (<c>quote_approval_policy</c>), or
    /// <see langword="null"/> (the default) to keep its policy. Past quotes stay. Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.QuotesWrite"/>); <see cref="StatusesApi.SetQuotePolicyAsync"/>
    /// changes the policy alone.
    /// </summary>
    public QuoteApprovalPolicy? QuoteApprovalPolicy { get; init; }

    /// <summary>
    /// Gets the format of <see cref="Text"/> (<c>content_type</c>), such as
    /// <see cref="StatusContentType.Markdown"/>, or <see langword="null"/> (the default) for the
    /// server's default. Pass <see cref="StatusSource.ContentType"/> to keep the format the status
    /// was written in. Only a server whose <see cref="Servers.ServerInfo.PostFormats"/> lists the
    /// format takes it (<see cref="Servers.ServerFeature.PostFormats"/>).
    /// </summary>
    public StatusContentType? ContentType { get; init; }

    internal void Validate(string parameterName, bool requireMediaDescriptions) {
        PostStatusParameters.ValidateMediaOrPoll(MediaIds, Poll, parameterName);

        foreach (var attributes in MediaAttributes) {
            if (attributes is null || string.IsNullOrEmpty(attributes.Id)) {
                throw new ArgumentException("Each media attribute needs the attachment's ID.", parameterName);
            }

            if (!MediaIds.Contains(attributes.Id)) {
                throw new ArgumentException(
                    $"Media attributes apply only to media in MediaIds, and {attributes.Id} is not there.",
                    parameterName);
            }

            MediaApi.ValidateFocus(attributes.Focus, parameterName);

            if (requireMediaDescriptions && attributes.Description is not null
                && string.IsNullOrWhiteSpace(attributes.Description)) {
                throw MediaApi.MissingDescription(nameof(MediaAttributeParameters.Description));
            }
        }
    }

    internal EditStatusBody ToBody() => new() {
        Status = Text,
        SpoilerText = SpoilerText ?? string.Empty,
        Sensitive = Sensitive,
        Language = Language,
        MediaIds = MediaIds,
        MediaAttributes = MediaAttributes.Count > 0
            ? [
                .. MediaAttributes.Select(static attributes => new MediaAttributeBody {
                    Id = attributes.Id,
                    Description = attributes.Description,
                    Focus = attributes.Focus is { } focus ? MediaApi.FormatFocus(focus) : null,
                }),
            ]
            : null,
        Poll = Poll?.ToBody(),
        QuoteApprovalPolicy = QuoteApprovalPolicy is { Value: not null } ? QuoteApprovalPolicy : null,
        ContentType = ContentType is { Value: not null } ? ContentType : null,
    };
}
