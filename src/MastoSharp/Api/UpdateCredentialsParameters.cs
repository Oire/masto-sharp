using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The changes to the user's own account, for <see cref="AccountsApi.UpdateCredentialsAsync"/>.
/// A member left <see langword="null"/> is not sent, so it stays as it is; at least one must be
/// given.
/// </summary>
/// <remarks>
/// With <see cref="Avatar"/> or <see cref="Header"/>, the request goes as a multipart form;
/// otherwise as JSON. The text members are plain text, not HTML.
/// </remarks>
public sealed record UpdateCredentialsParameters {
    /// <summary>Gets the new display name (<c>display_name</c>); an empty one clears it.</summary>
    public string? DisplayName { get; init; }

    /// <summary>Gets the new bio, as plain text (<c>note</c>); an empty one clears it.</summary>
    public string? Note { get; init; }

    /// <summary>
    /// Gets the new avatar (<c>avatar</c>), a PNG, GIF or JPEG image that Mastodon scales down to
    /// 400 by 400 pixels. Its stream stays the caller's. To remove the avatar, use
    /// <see cref="ProfileApi.DeleteAvatarAsync"/>.
    /// </summary>
    public FileUpload? Avatar { get; init; }

    /// <summary>
    /// Gets the avatar's new description, its alt text (<c>avatar_description</c>); an empty one
    /// clears it. Mastodon 4.6.1 (<see cref="Servers.ServerFeature.ImageDescriptions"/>).
    /// </summary>
    public string? AvatarDescription { get; init; }

    /// <summary>
    /// Gets the new header image (<c>header</c>), a PNG, GIF or JPEG image that Mastodon scales
    /// down to 1500 by 500 pixels. Its stream stays the caller's. To remove the header, use
    /// <see cref="ProfileApi.DeleteHeaderAsync"/>.
    /// </summary>
    public FileUpload? Header { get; init; }

    /// <summary>
    /// Gets the header image's new description, its alt text (<c>header_description</c>); an
    /// empty one clears it. Mastodon 4.6.1 (<see cref="Servers.ServerFeature.ImageDescriptions"/>).
    /// </summary>
    public string? HeaderDescription { get; init; }

    /// <summary>Gets whether the user approves each follow request by hand (<c>locked</c>).</summary>
    public bool? Locked { get; init; }

    /// <summary>Gets whether the account is marked as automated (<c>bot</c>).</summary>
    public bool? Bot { get; init; }

    /// <summary>
    /// Gets whether the account is offered in discovery, such as the profile directory
    /// (<c>discoverable</c>).
    /// </summary>
    public bool? Discoverable { get; init; }

    /// <summary>
    /// Gets whether anyone may find the user's public posts by searching (<c>indexable</c>).
    /// Mastodon 4.2.
    /// </summary>
    public bool? Indexable { get; init; }

    /// <summary>
    /// Gets whether to hide who the user follows and who follows them (<c>hide_collections</c>).
    /// Mastodon 4.1.
    /// </summary>
    public bool? HideCollections { get; init; }

    /// <summary>
    /// Gets the profile's new fields (<c>fields_attributes</c>), which replace all the current
    /// ones; an empty list removes them all (it is sent as one blank field, which the server
    /// skips). Mastodon takes four by default (<c>max_profile_fields</c> in the instance
    /// document).
    /// </summary>
    public IReadOnlyList<ProfileFieldParameters>? Fields { get; init; }

    /// <summary>
    /// Gets the new default visibility of the user's statuses (<c>source[privacy]</c>):
    /// <see cref="StatusVisibility.Public"/>, <see cref="StatusVisibility.Unlisted"/> or
    /// <see cref="StatusVisibility.Private"/>.
    /// </summary>
    public StatusVisibility? Privacy { get; init; }

    /// <summary>
    /// Gets whether the user's statuses are marked sensitive by default (<c>source[sensitive]</c>).
    /// </summary>
    public bool? Sensitive { get; init; }

    /// <summary>
    /// Gets the new default language of the user's statuses, an ISO 639-1 code such as <c>en</c>
    /// (<c>source[language]</c>).
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets who may quote the user's new statuses by default (<c>source[quote_policy]</c>):
    /// <see cref="QuoteApprovalPolicy.Public"/>, <see cref="QuoteApprovalPolicy.Followers"/> or
    /// <see cref="QuoteApprovalPolicy.Nobody"/>. Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public QuoteApprovalPolicy? QuotePolicy { get; init; }

    /// <summary>
    /// Gets whether the user's new statuses start with a content warning field
    /// (<c>source[spoiler_field]</c>). Mastodon 5.0.
    /// </summary>
    public bool? SpoilerField { get; init; }

    /// <summary>
    /// Gets the websites allowed to credit the user as an author (<c>attribution_domains</c>),
    /// which replace the current ones; an empty list removes them all. Mastodon 4.4 takes up to
    /// ten.
    /// </summary>
    public IReadOnlyList<string>? AttributionDomains { get; init; }

    internal bool IsEmpty =>
        DisplayName is null && Note is null && Avatar is null && AvatarDescription is null && Header is null
        && HeaderDescription is null && Locked is null && Bot is null && Discoverable is null && Indexable is null
        && HideCollections is null && Fields is null && SourceBody() is null && AttributionDomains is null;

    internal UpdateCredentialsBody ToBody() => new() {
        DisplayName = DisplayName,
        Note = Note,
        AvatarDescription = AvatarDescription,
        HeaderDescription = HeaderDescription,
        Locked = Locked,
        Bot = Bot,
        Discoverable = Discoverable,
        Indexable = Indexable,
        HideCollections = HideCollections,
        AttributionDomains = AttributionDomains,
        FieldsAttributes = ProfileContent.ToFieldsBody(Fields),
        Source = SourceBody(),
    };

    // The posting defaults go in a nested source object, left out when none is given; an open
    // enum with no value is left out, as on a post.
    private CredentialsSourceBody? SourceBody() {
        var privacy = Privacy?.Value;
        var quotePolicy = QuotePolicy?.Value;

        return privacy is null && Sensitive is null && Language is null && quotePolicy is null && SpoilerField is null
            ? null
            : new CredentialsSourceBody {
                Privacy = privacy,
                Sensitive = Sensitive,
                Language = Language,
                QuotePolicy = quotePolicy,
                SpoilerField = SpoilerField,
            };
    }
}
