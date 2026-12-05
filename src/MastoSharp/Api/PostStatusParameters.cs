using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A status to post, for <see cref="StatusesApi.PostAsync"/> and
/// <see cref="StatusesApi.ScheduleAsync"/>. It needs <see cref="Text"/>, <see cref="MediaIds"/>,
/// a <see cref="Poll"/> or a <see cref="QuotedStatusId"/> (Mastodon 4.5 posts a quote with no
/// text), and media and a poll exclude each other. A member left at its default is
/// not sent, so the server's default (or the user's preference) applies.
/// </summary>
public sealed record PostStatusParameters {
    /// <summary>
    /// Gets the status's text (<c>status</c>), plain text unless <see cref="ContentType"/> says
    /// otherwise; mentions, hashtags and links in it are found by the server. May be
    /// <see langword="null"/> when there is media, a poll or a quoted status.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Gets the IDs of uploaded media to attach (<c>media_ids</c>), in order. Empty by default.
    /// Cannot be combined with <see cref="Poll"/>.
    /// </summary>
    public IReadOnlyList<string> MediaIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the poll to attach (<c>poll</c>), or <see langword="null"/> (the default) for none.
    /// Cannot be combined with <see cref="MediaIds"/>. Mastodon 2.8
    /// (<see cref="Servers.ServerFeature.Polls"/>).
    /// </summary>
    public PollParameters? Poll { get; init; }

    /// <summary>
    /// Gets the ID of the status this one replies to (<c>in_reply_to_id</c>), or
    /// <see langword="null"/> (the default) for a status that is not a reply.
    /// </summary>
    public string? InReplyToId { get; init; }

    /// <summary>
    /// Gets whether the status's media is marked sensitive, hidden until opened
    /// (<c>sensitive</c>; sent only when <see langword="true"/>).
    /// </summary>
    public bool Sensitive { get; init; }

    /// <summary>
    /// Gets the content warning shown before the text, which stays collapsed until opened
    /// (<c>spoiler_text</c>), or <see langword="null"/> (the default) for none.
    /// </summary>
    public string? SpoilerText { get; init; }

    /// <summary>
    /// Gets who can see the status (<c>visibility</c>), or <see langword="null"/> (the default)
    /// for the user's default visibility.
    /// </summary>
    public StatusVisibility? Visibility { get; init; }

    /// <summary>
    /// Gets the status's language, an ISO 639 code such as <c>en</c> (<c>language</c>), or
    /// <see langword="null"/> (the default) for the server to guess.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the ID of the status to quote (<c>quoted_status_id</c>), or <see langword="null"/>
    /// (the default) for none. The server refuses a quote that the quoted status's policy does not
    /// allow. Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>). On the servers that
    /// take <c>quote_id</c> instead (Mitra, Fedibird, Friendica, Sharkey, Firefish, and Pleroma
    /// before 2.10.0 and Akkoma before 3.18.0, or either when its version is unknown), the client
    /// sends that, from the server it talks to (<see cref="MastodonClient.GetServerAsync"/>, which
    /// detects it on the first quote when <see cref="MastodonClientOptions.Server"/> was not
    /// given); a server that cannot be detected gets <c>quoted_status_id</c>.
    /// </summary>
    public string? QuotedStatusId { get; init; }

    /// <summary>
    /// Gets who may quote the new status (<c>quote_approval_policy</c>), or <see langword="null"/>
    /// (the default) for the user's default. A private or direct status can be quoted by nobody
    /// whatever this says. Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public QuoteApprovalPolicy? QuoteApprovalPolicy { get; init; }

    /// <summary>
    /// Gets the format of <see cref="Text"/> (<c>content_type</c>), such as
    /// <see cref="StatusContentType.Markdown"/>, or <see langword="null"/> (the default) for the
    /// server's default, plain text on most. Only a server whose
    /// <see cref="Servers.ServerInfo.PostFormats"/> lists the format takes it
    /// (<see cref="Servers.ServerFeature.PostFormats"/>).
    /// </summary>
    public StatusContentType? ContentType { get; init; }

    /// <summary>
    /// Gets whether the status stays on the user's server, never sent to other servers
    /// (<c>local_only</c>), or <see langword="null"/> (the default) for the server's default.
    /// glitch-soc's, Hometown's and GoToSocial's, not Mastodon's
    /// (<see cref="Servers.ServerFeature.LocalOnlyPosts"/>); on Akkoma and Pleroma, set
    /// <see cref="Visibility"/> to <see cref="StatusVisibility.Local"/> instead.
    /// </summary>
    public bool? LocalOnly { get; init; }

    /// <summary>
    /// Gets how long after posting the status deletes itself (<c>expires_in</c>, sent in whole
    /// seconds), or <see langword="null"/> (the default) for a status that stays. Akkoma's,
    /// Pleroma's and Fedibird's, not Mastodon's (<see cref="Servers.ServerFeature.ExpiringPosts"/>);
    /// Akkoma and Pleroma refuse an hour or less, Fedibird 40 seconds or less.
    /// </summary>
    public TimeSpan? ExpiresIn { get; init; }

    /// <summary>
    /// Gets who may favorite, reply to and reblog the status (<c>interaction_policy</c>), or
    /// <see langword="null"/> (the default) for the user's default for its visibility.
    /// GoToSocial's, not Mastodon's (<see cref="Servers.ServerFeature.InteractionPolicies"/>).
    /// </summary>
    public InteractionPolicy? InteractionPolicy { get; init; }

    /// <summary>
    /// Gets the key that makes posting idempotent (the <c>Idempotency-Key</c> header), or
    /// <see langword="null"/> (the default) for a new one on each call. A caller that retries a post
    /// after a connection failure, not knowing whether the server received it, passes the same key
    /// each time, so the server, which remembers keys for an hour, does not post it twice.
    /// </summary>
    public string? IdempotencyKey { get; init; }

    internal void Validate(string parameterName) {
        if (string.IsNullOrWhiteSpace(Text) && MediaIds.Count == 0 && Poll is null
            && string.IsNullOrEmpty(QuotedStatusId)) {
            throw new ArgumentException("A status needs text, media, a poll or a quoted status.", parameterName);
        }

        ValidateMediaOrPoll(MediaIds, Poll, parameterName);

        if (ExpiresIn is { } expiresIn && expiresIn < TimeSpan.FromSeconds(1)) {
            throw new ArgumentOutOfRangeException(
                parameterName, expiresIn, "A status cannot expire in less than a second.");
        }
    }

    // Shared with EditStatusParameters: media and a poll exclude each other.
    internal static void ValidateMediaOrPoll(IReadOnlyList<string> mediaIds, PollParameters? poll, string parameterName) {
        if (mediaIds.Count > 0 && poll is not null) {
            throw new ArgumentException("A status cannot have both media and a poll.", parameterName);
        }
    }

    // The servers StatusesApi names take the quoted status as quote_id, the others as
    // quoted_status_id.
    internal PostStatusBody ToBody(DateTimeOffset? scheduledAt, bool quoteAsQuoteId = false) => new() {
        Status = Text,
        MediaIds = MediaIds.Count > 0 ? MediaIds : null,
        Poll = Poll?.ToBody(),
        InReplyToId = InReplyToId,
        Sensitive = Sensitive ? true : null,
        SpoilerText = SpoilerText,
        Visibility = Visibility,
        Language = Language,
        ScheduledAt = scheduledAt,
        QuotedStatusId = quoteAsQuoteId ? null : QuotedStatusId,
        QuoteId = quoteAsQuoteId ? QuotedStatusId : null,
        QuoteApprovalPolicy = QuoteApprovalPolicy,
        ContentType = ContentType is { Value: not null } ? ContentType : null,
        LocalOnly = LocalOnly,
        ExpiresIn = ExpiresIn is { } expiresIn ? (long)expiresIn.TotalSeconds : null,
        InteractionPolicy = InteractionPolicy?.ToBody(),
    };
}
