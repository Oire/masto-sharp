using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// An account and its profile, local or on another server. A plain record, not sealed, so that
/// the signed-in user's own account can add what only its owner sees.
/// </summary>
/// <remarks>
/// Text the server sends as HTML (<see cref="Note"/>, a field's value) is passed on as it came:
/// untrusted, for the caller to sanitize.
/// </remarks>
public record Account {
    private readonly PleromaAccountExtensions? pleroma;

    /// <summary>
    /// Gets the account's ID on this server: a string, not always a number. Order IDs with
    /// <see cref="MastodonId.Compare"/>.
    /// </summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the username, without the domain.</summary>
    public string Username { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the handle as this server writes it: <see cref="Username"/> for a local account,
    /// <c>username@domain</c> for a remote one.
    /// </summary>
    public string Acct { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the profile's web page, or <see langword="null"/> when the server gave
    /// none.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>Gets the account's ActivityPub identifier, which federation uses.</summary>
    public string Uri { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the display name, which may be empty and may contain custom emoji shortcodes.</summary>
    public string DisplayName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the profile's bio, as HTML: untrusted, for the caller to sanitize.</summary>
    public string Note { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the avatar, which may be animated.</summary>
    public string Avatar { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of a still copy of the avatar.</summary>
    public string AvatarStatic { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the avatar's description (its alt text), or <see langword="null"/> when the server
    /// sent none. Mastodon 4.6.1 (<see cref="Servers.ServerFeature.ImageDescriptions"/>).
    /// </summary>
    public string? AvatarDescription { get; init; }

    /// <summary>
    /// Gets the address of the profile's header image, which ends in
    /// <c>/headers/original/missing.png</c> on Mastodon when there is none.
    /// </summary>
    public string Header { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of a still copy of the header image.</summary>
    public string HeaderStatic { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the header image's description (its alt text), or <see langword="null"/> when the
    /// server sent none. Mastodon 4.6.1 (<see cref="Servers.ServerFeature.ImageDescriptions"/>).
    /// </summary>
    public string? HeaderDescription { get; init; }

    /// <summary>Gets whether the account approves each follow request by hand.</summary>
    public bool Locked { get; init; }

    /// <summary>Gets the profile's fields (its metadata). Empty when it has none.</summary>
    public IReadOnlyList<AccountField> Fields { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the custom emoji used in the display name, the bio and the fields. Empty when there
    /// are none.
    /// </summary>
    public IReadOnlyList<CustomEmoji> Emojis { get; init => field = value ?? []; } = [];

    /// <summary>Gets whether the account says it is automated (a bot).</summary>
    public bool Bot { get; init; }

    /// <summary>Gets whether the account is a group.</summary>
    public bool Group { get; init; }

    /// <summary>
    /// Gets whether the account opted into discovery, such as the profile directory, or
    /// <see langword="null"/> when it has not said.
    /// </summary>
    public bool? Discoverable { get; init; }

    /// <summary>
    /// Gets whether the account's public posts may be indexed for search, or
    /// <see langword="null"/> when the server did not say (Mastodon before 4.2, other servers).
    /// </summary>
    public bool? Indexable { get; init; }

    /// <summary>
    /// Gets whether a local account opted out of search engine indexing, or
    /// <see langword="null"/> when the server did not say.
    /// </summary>
    public bool? Noindex { get; init; }

    /// <summary>
    /// Gets the account its owner moved to, which makes this profile inactive, or
    /// <see langword="null"/> when it has not moved (or is suspended).
    /// </summary>
    public Account? Moved { get; init; }

    /// <summary>Gets whether the account is a memorial for someone who has died.</summary>
    public bool Memorial { get; init; }

    /// <summary>Gets whether the account is suspended.</summary>
    public bool Suspended { get; init; }

    /// <summary>
    /// Gets whether the server limited (silenced) the account, which a client shows behind a
    /// warning.
    /// </summary>
    public bool Limited { get; init; }

    /// <summary>Gets when the account was created (Mastodon gives midnight UTC of that day).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Gets the day of the account's most recent status, at midnight UTC, or
    /// <see langword="null"/> when it has none.
    /// </summary>
    public DateTimeOffset? LastStatusAt { get; init; }

    /// <summary>Gets how many statuses the account has posted.</summary>
    public int StatusesCount { get; init; }

    /// <summary>Gets how many followers the server reports for the account.</summary>
    public int FollowersCount { get; init; }

    /// <summary>Gets how many accounts the server reports the account follows.</summary>
    public int FollowingCount { get; init; }

    /// <summary>
    /// Gets whether the account hides who it follows and who follows it, or
    /// <see langword="null"/> when the server did not say.
    /// </summary>
    public bool? HideCollections { get; init; }

    /// <summary>
    /// Gets whether the profile shows a media tab, or <see langword="null"/> when the server did
    /// not say (before Mastodon 4.6).
    /// </summary>
    public bool? ShowMedia { get; init; }

    /// <summary>
    /// Gets whether the profile's media tab includes replies, or <see langword="null"/> when the
    /// server did not say (before Mastodon 4.6).
    /// </summary>
    public bool? ShowMediaReplies { get; init; }

    /// <summary>
    /// Gets whether the profile shows a featured tab, or <see langword="null"/> when the server
    /// did not say (before Mastodon 4.6).
    /// </summary>
    public bool? ShowFeatured { get; init; }

    /// <summary>
    /// Gets the roles a local account shows on its profile. Empty when it shows none, and for a
    /// remote account.
    /// </summary>
    public IReadOnlyList<AccountRole> Roles { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets who may feature the account in a collection, or <see langword="null"/> when the
    /// server did not say. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public FeatureApproval? FeatureApproval { get; init; }

    /// <summary>
    /// Gets whether the server could not verify the account's handle. Such an account has a handle
    /// unique on this server, which may not reflect its real username or server and may not
    /// resolve elsewhere. Mastodon 5.0.
    /// </summary>
    public bool InvalidHandle { get; init; }

    /// <summary>
    /// Gets whether the account is one of its server's administrators, or <see langword="null"/>
    /// when the server did not say (Akkoma's and Pleroma's <c>pleroma.is_admin</c>, which they may
    /// hide; Mastodon shows <see cref="Roles"/> instead).
    /// </summary>
    [JsonIgnore]
    public bool? IsAdmin => pleroma?.IsAdmin;

    /// <summary>
    /// Gets whether the account is one of its server's moderators, or <see langword="null"/> when
    /// the server did not say (Akkoma's and Pleroma's <c>pleroma.is_moderator</c>, which they may
    /// hide; Mastodon shows <see cref="Roles"/> instead).
    /// </summary>
    [JsonIgnore]
    public bool? IsModerator => pleroma?.IsModerator;

    /// <summary>
    /// Gets the address of the profile's background image, or <see langword="null"/> when it has
    /// none or the server did not say (Akkoma's and Pleroma's <c>pleroma.background_image</c>; not
    /// Mastodon's).
    /// </summary>
    [JsonIgnore]
    public string? BackgroundImage => pleroma?.BackgroundImage;

    /// <summary>
    /// Gets whether the account accepts chat messages, or <see langword="null"/> when the server
    /// did not say (Pleroma's <c>pleroma.accepts_chat_messages</c>,
    /// <see cref="Servers.ServerFeature.Chats"/>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public bool? AcceptsChatMessages => pleroma?.AcceptsChatMessages;

    /// <summary>
    /// Gets the address of the favicon of the account's server, or <see langword="null"/> when the
    /// server did not send it (Akkoma's and Pleroma's <c>pleroma.favicon</c>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public string? Favicon => pleroma?.Favicon;

    /// <summary>
    /// Gets how many of the user's private conversations are unread, on the user's own account, or
    /// <see langword="null"/> when the server did not say (Akkoma's and Pleroma's
    /// <c>pleroma.unread_conversation_count</c>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public int? UnreadConversationCount => pleroma?.UnreadConversationCount;

    /// <summary>
    /// Gets how many of the user's notifications are unread, on the user's own account, or
    /// <see langword="null"/> when the server did not say (Akkoma's and Pleroma's
    /// <c>pleroma.unread_notifications_count</c>; not Mastodon's, whose count is
    /// <see cref="Api.NotificationsApi.GetUnreadCountAsync"/>).
    /// </summary>
    [JsonIgnore]
    public int? UnreadNotificationsCount => pleroma?.UnreadNotificationsCount;

    /// <summary>
    /// Gets the <c>pleroma</c> object (Akkoma, Pleroma) as the wire has it, so an account is
    /// written back with all of it; <see langword="null"/> when the server sent none. Setting it
    /// reads the fields above. A <see cref="JsonElement"/>, not the internal type itself, because
    /// the public context's generated properties are public and cannot be of an internal type.
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("pleroma")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal JsonElement? PleromaObject {
        get;
        init {
            field = value;
            pleroma = value is { ValueKind: JsonValueKind.Object } element
                ? element.Deserialize(InternalJsonContext.Default.PleromaAccountExtensions)
                : null;
        }
    }
}
