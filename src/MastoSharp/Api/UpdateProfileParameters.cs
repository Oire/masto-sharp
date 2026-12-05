namespace Oire.MastoSharp.Api;

/// <summary>
/// The changes to the user's profile, for <see cref="ProfileApi.UpdateAsync"/>. A member left
/// <see langword="null"/> is not sent, so it stays as it is; at least one must be given.
/// Mastodon 4.6 (<see cref="Servers.ServerFeature.ProfileApi"/>).
/// </summary>
/// <remarks>
/// With <see cref="Avatar"/> or <see cref="Header"/>, the request goes as a multipart form;
/// otherwise as JSON. The text members are plain text, not HTML. The posting defaults are not
/// part of the profile: change them with <see cref="AccountsApi.UpdateCredentialsAsync"/>.
/// </remarks>
public sealed record UpdateProfileParameters {
    /// <summary>Gets the new display name (<c>display_name</c>); an empty one clears it.</summary>
    public string? DisplayName { get; init; }

    /// <summary>Gets the new bio, as plain text (<c>note</c>); an empty one clears it.</summary>
    public string? Note { get; init; }

    /// <summary>
    /// Gets the new avatar (<c>avatar</c>), a PNG, GIF or JPEG image. Its stream stays the
    /// caller's. To remove the avatar, use <see cref="ProfileApi.DeleteAvatarAsync"/>.
    /// </summary>
    public FileUpload? Avatar { get; init; }

    /// <summary>
    /// Gets the avatar's new description, its alt text (<c>avatar_description</c>); an empty one
    /// clears it.
    /// </summary>
    public string? AvatarDescription { get; init; }

    /// <summary>
    /// Gets the new header image (<c>header</c>), a PNG, GIF or JPEG image. Its stream stays the
    /// caller's. To remove the header, use <see cref="ProfileApi.DeleteHeaderAsync"/>.
    /// </summary>
    public FileUpload? Header { get; init; }

    /// <summary>
    /// Gets the header image's new description, its alt text (<c>header_description</c>); an
    /// empty one clears it.
    /// </summary>
    public string? HeaderDescription { get; init; }

    /// <summary>Gets whether the user approves each follow request by hand (<c>locked</c>).</summary>
    public bool? Locked { get; init; }

    /// <summary>Gets whether the account is marked as automated (<c>bot</c>).</summary>
    public bool? Bot { get; init; }

    /// <summary>
    /// Gets whether the account is offered in discovery, such as the profile directory and
    /// collections (<c>discoverable</c>).
    /// </summary>
    public bool? Discoverable { get; init; }

    /// <summary>
    /// Gets whether to hide who the user follows and who follows them (<c>hide_collections</c>).
    /// It has nothing to do with collections of accounts, which came later.
    /// </summary>
    public bool? HideCollections { get; init; }

    /// <summary>
    /// Gets whether anyone may find the user's public posts by searching (<c>indexable</c>).
    /// </summary>
    public bool? Indexable { get; init; }

    /// <summary>Gets whether the profile shows a Media tab (<c>show_media</c>).</summary>
    public bool? ShowMedia { get; init; }

    /// <summary>
    /// Gets whether the Media tab includes media from the user's replies (<c>show_media_replies</c>).
    /// </summary>
    public bool? ShowMediaReplies { get; init; }

    /// <summary>Gets whether the profile shows a Featured tab (<c>show_featured</c>).</summary>
    public bool? ShowFeatured { get; init; }

    /// <summary>
    /// Gets the websites allowed to credit the user as an author (<c>attribution_domains</c>),
    /// which replace the current ones; an empty list removes them all. Mastodon takes up to ten.
    /// </summary>
    public IReadOnlyList<string>? AttributionDomains { get; init; }

    /// <summary>
    /// Gets the profile's new fields (<c>fields_attributes</c>), which replace all the current
    /// ones; an empty list removes them all (it is sent as one blank field, which the server
    /// skips). Mastodon takes four by default (<c>max_profile_fields</c> in the instance
    /// document).
    /// </summary>
    public IReadOnlyList<ProfileFieldParameters>? Fields { get; init; }

    internal bool IsEmpty =>
        DisplayName is null && Note is null && Avatar is null && AvatarDescription is null && Header is null
        && HeaderDescription is null && Locked is null && Bot is null && Discoverable is null
        && HideCollections is null && Indexable is null && ShowMedia is null && ShowMediaReplies is null
        && ShowFeatured is null && AttributionDomains is null && Fields is null;

    internal UpdateProfileBody ToBody() => new() {
        DisplayName = DisplayName,
        Note = Note,
        AvatarDescription = AvatarDescription,
        HeaderDescription = HeaderDescription,
        Locked = Locked,
        Bot = Bot,
        Discoverable = Discoverable,
        HideCollections = HideCollections,
        Indexable = Indexable,
        ShowMedia = ShowMedia,
        ShowMediaReplies = ShowMediaReplies,
        ShowFeatured = ShowFeatured,
        AttributionDomains = AttributionDomains,
        FieldsAttributes = ProfileContent.ToFieldsBody(Fields),
    };
}
