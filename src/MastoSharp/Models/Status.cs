using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A status (a post, or toot): its text, media, poll, quote and counts, and what the signed-in
/// user did with it. A reblog (a boost) is a status of its own whose <see cref="Reblog"/> is the
/// boosted one. A plain record, not sealed, so that a trending status as moderators see it
/// (<see cref="Admin.AdminTrendsStatus"/>) can add whether it waits for review.
/// </summary>
/// <remarks>
/// <see cref="Content"/> is HTML as the server sent it: untrusted, for the caller to sanitize.
/// Mastodon 5.0's interface calls favorites "likes"; the API, and the library, keep the old name.
/// </remarks>
public record Status {
    private readonly PleromaStatusExtensions? pleroma;
    private readonly Quote? pleromaQuote;

    /// <summary>
    /// Gets the status's ID on this server: a string, not always a number. Order IDs with
    /// <see cref="MastodonId.Compare"/>.
    /// </summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the status's ActivityPub identifier, which federation uses.</summary>
    public string Uri { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the status's web page, or <see langword="null"/> when there is none
    /// (a reblog, on some servers).
    /// </summary>
    public string? Url { get; init; }

    /// <summary>Gets when the status was posted.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Gets when the status was last edited, or <see langword="null"/> when it never was.
    /// Mastodon 3.5 (<see cref="Servers.ServerFeature.Edit"/>).
    /// </summary>
    public DateTimeOffset? EditedAt { get; init; }

    /// <summary>Gets the account that posted the status.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the status's text, as HTML: untrusted, for the caller to sanitize. Empty for a reblog,
    /// whose text is in <see cref="Reblog"/>.
    /// </summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the plain-text source of the status, which the server sends in place of
    /// <see cref="Content"/> when the status is deleted, so it can be redrafted; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>Gets who can see the status.</summary>
    public StatusVisibility Visibility { get; init; }

    /// <summary>Gets whether the status's media is marked sensitive, to be hidden until opened.</summary>
    public bool Sensitive { get; init; }

    /// <summary>
    /// Gets the content warning (the summary shown before the text, which stays collapsed until
    /// opened), or an empty string when there is none.
    /// </summary>
    public string SpoilerText { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the status's language, as an ISO 639 code such as <c>en</c>, or
    /// <see langword="null"/> when it is not known.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>Gets the media attached to the status. Empty when there is none.</summary>
    public IReadOnlyList<MediaAttachment> MediaAttachments { get; init => field = value ?? []; } = [];

    /// <summary>Gets the accounts the status mentions. Empty when there are none.</summary>
    public IReadOnlyList<StatusMention> Mentions { get; init => field = value ?? []; } = [];

    /// <summary>Gets the hashtags in the status. Empty when there are none.</summary>
    public IReadOnlyList<Tag> Tags { get; init => field = value ?? []; } = [];

    /// <summary>Gets the custom emoji used in the status. Empty when there are none.</summary>
    public IReadOnlyList<CustomEmoji> Emojis { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the application the status was posted from, or <see langword="null"/> when the server
    /// does not say (for a remote status, or when its author hides it).
    /// </summary>
    public StatusApplication? Application { get; init; }

    /// <summary>
    /// Gets the ID of the status this one replies to, or <see langword="null"/> when it is not a
    /// reply.
    /// </summary>
    public string? InReplyToId { get; init; }

    /// <summary>
    /// Gets the ID of the account this status replies to, or <see langword="null"/> when it is not
    /// a reply. In a chain of self-replies under another account's status, Mastodon may give that
    /// other account here.
    /// </summary>
    public string? InReplyToAccountId { get; init; }

    /// <summary>
    /// Gets the status this one reblogs (boosts), or <see langword="null"/> when it is not a
    /// reblog.
    /// </summary>
    public Status? Reblog { get; init; }

    /// <summary>Gets the status's poll, or <see langword="null"/> when it has none.</summary>
    public Poll? Poll { get; init; }

    /// <summary>
    /// Gets the preview card of the first link in the status, or <see langword="null"/> when there
    /// is none.
    /// </summary>
    public PreviewCard? Card { get; init; }

    /// <summary>
    /// Gets the status this one quotes, or <see langword="null"/> when it quotes none. Mastodon 4.4
    /// (<see cref="Servers.ServerFeature.QuotesRead"/>).
    /// </summary>
    /// <remarks>
    /// Read the same way on every server: Mastodon's <c>quote</c>; the quoted status itself that
    /// Akkoma and Fedibird send as <c>quote</c>, read as an <see cref="QuoteState.Accepted"/> quote;
    /// Akkoma's and Fedibird's <c>quote_id</c> without a status (one the user may not see), read as
    /// <see cref="QuoteState.Unauthorized"/>; and, when there is no <c>quote</c>, Pleroma's
    /// <c>pleroma.quote</c>, <c>pleroma.quote_id</c> and <c>pleroma.quote_visible</c>. A status
    /// read from those servers is written back with Mastodon's <c>quote</c>, which reads back the
    /// same.
    /// </remarks>
    public Quote? Quote { get => field ?? pleromaQuote ?? QuoteFromId(QuoteId); init; }

    /// <summary>
    /// Gets who may quote the status, and whether the user may, or <see langword="null"/> when the
    /// server did not say. Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public QuoteApproval? QuoteApproval { get; init; }

    /// <summary>Gets how many times the status was reblogged (boosted).</summary>
    public int ReblogsCount { get; init; }

    /// <summary>Gets how many times the status was favorited (liked in Mastodon 5.0's interface).</summary>
    [JsonPropertyName(WireNames.FavoritesCount)]
    public int FavoritesCount { get; init; }

    /// <summary>Gets how many accepted quotes the status has. Mastodon 4.4.</summary>
    public int QuotesCount { get; init; }

    /// <summary>Gets how many replies the status has.</summary>
    public int RepliesCount { get; init; }

    /// <summary>
    /// Gets whether the user favorited the status, or <see langword="null"/> when there is no
    /// signed-in user.
    /// </summary>
    [JsonPropertyName(WireNames.Favorited)]
    public bool? Favorited { get; init; }

    /// <summary>
    /// Gets whether the user reblogged (boosted) the status, or <see langword="null"/> when there
    /// is no signed-in user.
    /// </summary>
    public bool? Reblogged { get; init; }

    /// <summary>
    /// Gets whether the user muted notifications from the status's conversation, or
    /// <see langword="null"/> when there is no signed-in user.
    /// </summary>
    public bool? Muted { get; init; }

    /// <summary>
    /// Gets whether the user bookmarked the status (saved it, in Mastodon 5.0's interface), or
    /// <see langword="null"/> when there is no signed-in user.
    /// </summary>
    public bool? Bookmarked { get; init; }

    /// <summary>
    /// Gets whether the user pinned the status to their profile, or <see langword="null"/> when
    /// there is no signed-in user or the status cannot be pinned.
    /// </summary>
    public bool? Pinned { get; init; }

    /// <summary>
    /// Gets the user's filters that matched the status, with what they matched. Empty when none
    /// did, or there is no signed-in user. Mastodon 4.0 (<see cref="Servers.ServerFeature.FiltersV2"/>).
    /// </summary>
    public IReadOnlyList<FilterResult> Filtered { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the collections whose address the status's text links to, as the server recognized
    /// them, for a client to show as previews and open in the app. Empty when there are none, or
    /// the server does not send them. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public IReadOnlyList<Collection> TaggedCollections { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the emoji the accounts reacted to the status with, each with its count and whether the
    /// user is among them, in the order the server gives them. Empty when there are none, and on
    /// Mastodon, which has no reactions to posts. An extension of Akkoma, Pleroma, Fedibird, Mitra,
    /// Iceshrimp.NET, Sharkey and other servers (<see cref="Servers.ServerFeature.EmojiReactions"/>),
    /// read from whichever field the server sends them in (<c>emoji_reactions</c>,
    /// <c>reactions</c> or <c>pleroma.emoji_reactions</c>), with each name written the same way
    /// on every server (<see cref="EmojiReaction.Name"/>). Reacting is
    /// <see cref="ReactionsApi.ReactAsync"/>.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<EmojiReaction> EmojiReactions =>
        ReactionEmoji.Normalize(FirstNonEmpty(WireEmojiReactions, Reactions, Pleroma?.EmojiReactions));

    /// <summary>
    /// Gets whether the status stays on its server, not federated to others, or
    /// <see langword="null"/> when the server did not say. Read from glitch-soc's, Hometown's and
    /// GoToSocial's <c>local_only</c>, and true for Akkoma's and Pleroma's
    /// <see cref="StatusVisibility.Local"/> (<see cref="Servers.ServerFeature.LocalOnlyPosts"/>).
    /// Not Mastodon's.
    /// </summary>
    [JsonIgnore]
    public bool? LocalOnly => WireLocalOnly ?? (Visibility == StatusVisibility.Local ? true : null);

    /// <summary>
    /// Gets who may favorite, reply to and reblog the status, or <see langword="null"/> when the
    /// server did not say. GoToSocial's, not Mastodon's
    /// (<see cref="Servers.ServerFeature.InteractionPolicies"/>).
    /// </summary>
    public InteractionPolicy? InteractionPolicy { get; init; }

    /// <summary>
    /// Gets when the status deletes itself, or <see langword="null"/> when it does not or the server
    /// did not say. Akkoma and Pleroma tell only the author (<c>pleroma.expires_at</c>), Fedibird
    /// everyone (the top-level <c>expires_at</c>, a time already past for a status that has
    /// expired) (<see cref="Servers.ServerFeature.ExpiringPosts"/>); not Mastodon's.
    /// </summary>
    [JsonIgnore]
    public DateTimeOffset? ExpiresAt => WireExpiresAt ?? PleromaStatusExtensions.ParseTime(Pleroma?.ExpiresAt);

    /// <summary>
    /// Gets the status's text as plain text, without HTML, or <see langword="null"/> when the
    /// server did not send it (Akkoma's and Pleroma's <c>pleroma.content</c>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public string? PlainTextContent => Pleroma?.PlainTextContent;

    /// <summary>
    /// Gets the content warning as plain text, or <see langword="null"/> when the server did not
    /// send it (Akkoma's and Pleroma's <c>pleroma.spoiler_text</c>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public string? PlainTextSpoilerText => Pleroma?.PlainTextSpoilerText;

    /// <summary>
    /// Gets the ID of the thread the status is in, the same for every status of the thread, or
    /// <see langword="null"/> when the server did not send it (Akkoma's and Pleroma's
    /// <c>pleroma.conversation_id</c>; not Mastodon's). Not a <see cref="Conversation"/>'s ID:
    /// that is <see cref="DirectConversationId"/>.
    /// </summary>
    [JsonIgnore]
    public string? ConversationId => Pleroma?.ConversationId;

    /// <summary>
    /// Gets the ID of the user's private conversation (<see cref="Conversation.Id"/>) the status
    /// is in, or <see langword="null"/> when it is in none or the server did not say (Akkoma's and
    /// Pleroma's <c>pleroma.direct_conversation_id</c>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public string? DirectConversationId => Pleroma?.DirectConversationId;

    /// <summary>
    /// Gets the handle of the account the status replies to (<see cref="Account.Acct"/>), or
    /// <see langword="null"/> when it is not a reply or the server did not say (Akkoma's and
    /// Pleroma's <c>pleroma.in_reply_to_account_acct</c>; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public string? InReplyToAccountAcct => Pleroma?.InReplyToAccountAcct;

    /// <summary>
    /// Gets whether the user may see the status this one replies to, or <see langword="null"/>
    /// when the server did not say (Akkoma's and Pleroma's <c>pleroma.parent_visible</c>; not
    /// Mastodon's).
    /// </summary>
    [JsonIgnore]
    public bool? ParentVisible => Pleroma?.ParentVisible;

    /// <summary>
    /// Gets when the author pinned the status to their profile, or <see langword="null"/> when it
    /// is not pinned or the server did not say (Akkoma's and Pleroma's <c>pleroma.pinned_at</c>;
    /// not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public DateTimeOffset? PinnedAt => PleromaStatusExtensions.ParseTime(Pleroma?.PinnedAt);

    /// <summary>
    /// Gets the top-level <c>local_only</c> (glitch-soc, Hometown, GoToSocial), as the wire has it,
    /// for <see cref="LocalOnly"/>; <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("local_only")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal bool? WireLocalOnly { get; init; }

    /// <summary>
    /// Gets the top-level <c>expires_at</c> (Fedibird), as the wire has it, for
    /// <see cref="ExpiresAt"/>; <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("expires_at")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal DateTimeOffset? WireExpiresAt { get; init; }

    /// <summary>
    /// Gets the top-level <c>quote_id</c> (Akkoma, Fedibird), as the wire has it, for
    /// <see cref="Quote"/>; <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonInclude]
    [JsonConverter(typeof(StringOrNumberConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal string? QuoteId { get; init; }

    /// <summary>
    /// Gets the top-level <c>emoji_reactions</c> (Fedibird, Akkoma 3.2 and later), as the wire has
    /// it, for <see cref="EmojiReactions"/>; <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("emoji_reactions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal IReadOnlyList<EmojiReaction>? WireEmojiReactions { get; init; }

    /// <summary>
    /// Gets the top-level <c>reactions</c> (Iceshrimp.NET, Sharkey), as the wire has it, for
    /// <see cref="EmojiReactions"/>; <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal IReadOnlyList<EmojiReaction>? Reactions { get; init; }

    /// <summary>
    /// Gets the <c>pleroma</c> object (Akkoma, Pleroma, Mitra) as the wire has it, so a status is
    /// written back with all of it; <see langword="null"/> when the server sent none. Setting it
    /// reads <see cref="Pleroma"/>. A <see cref="JsonElement"/>, not the internal type itself,
    /// because the public context's generated properties are public and cannot be of an internal
    /// type (<c>CS0053</c>).
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("pleroma")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal JsonElement? PleromaObject {
        get;
        init {
            field = value;
            pleroma = value is { ValueKind: JsonValueKind.Object } element
                ? element.Deserialize(InternalJsonContext.Default.PleromaStatusExtensions)
                : null;
            pleromaQuote = ReadPleromaQuote(pleroma);
        }
    }

    /// <summary>
    /// Gets the fields of the <c>pleroma</c> object the library reads, or <see langword="null"/>
    /// when the server sent none.
    /// </summary>
    internal PleromaStatusExtensions? Pleroma => pleroma;

    // Pleroma's own quote: the quoted status, or its ID alone when the user may not see it or it
    // is gone.
    private static Quote? ReadPleromaQuote(PleromaStatusExtensions? extensions) {
        if (extensions is null) {
            return null;
        }

        if (extensions.Quote is { ValueKind: JsonValueKind.Object } element
            && element.Deserialize(MastodonJsonContext.Default.Status) is { } quoted) {
            return new Quote {
                State = QuoteState.Accepted,
                QuotedStatus = quoted,
                QuotedStatusId = string.IsNullOrEmpty(extensions.QuoteId) ? quoted.Id : extensions.QuoteId,
            };
        }

        if (string.IsNullOrEmpty(extensions.QuoteId)) {
            return null;
        }

        return new Quote {
            State = extensions.QuoteVisible == false ? QuoteState.Unauthorized : QuoteState.Deleted,
            QuotedStatusId = extensions.QuoteId,
        };
    }

    // Akkoma's and Fedibird's quote_id with no quote beside it: a quote the user may not see.
    private static Quote? QuoteFromId(string? quoteId) =>
        string.IsNullOrEmpty(quoteId)
            ? null
            : new Quote { State = QuoteState.Unauthorized, QuotedStatusId = quoteId };

    private static IReadOnlyList<EmojiReaction>? FirstNonEmpty(params ReadOnlySpan<IReadOnlyList<EmojiReaction>?> lists) {
        foreach (var list in lists) {
            if (list is { Count: > 0 }) {
                return list;
            }
        }

        return null;
    }
}
