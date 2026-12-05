using Microsoft.Extensions.Logging;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp;

/// <summary>
/// A client for one Mastodon-compatible server, acting as one account (or anonymously). It is
/// safe to call from several threads at once, and it is not disposable: without a caller's
/// <see cref="HttpClient"/> it shares one process-wide client with every other instance.
/// </summary>
/// <remarks>
/// A client never changes its access token: another account is another client. The token goes
/// only into the <c>Authorization</c> header of each request; it is never logged and never put
/// into a shared <see cref="HttpClient"/>'s default headers.
/// </remarks>
public sealed partial class MastodonClient {
    private readonly Lock detectionGate = new();
    private ServerInfo? server;
    private Task<ServerInfo>? detection;

    /// <summary>
    /// Initializes a client for the server at <paramref name="baseUri"/>.
    /// </summary>
    /// <param name="baseUri">
    /// The server that serves the API (<c>ServerInfo.ApiBaseUri</c> after detection). Only its
    /// scheme, host and port are kept; a path is ignored.
    /// </param>
    /// <param name="accessToken">
    /// The user's (or the app's) access token, or <see langword="null"/> to make anonymous calls,
    /// such as reading another server's public timeline or its instance document.
    /// </param>
    /// <param name="options">The options, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="baseUri"/> is not an absolute <c>http</c> or <c>https</c> URI.
    /// </exception>
    public MastodonClient(Uri baseUri, string? accessToken, MastodonClientOptions? options = null) {
        ArgumentNullException.ThrowIfNull(baseUri);

        BaseUri = NormalizeBaseUri(baseUri);
        Options = options ?? new MastodonClientOptions();
        HasAccessToken = !string.IsNullOrEmpty(accessToken);
        Http = new MastodonHttp(BaseUri, HasAccessToken ? accessToken : null, Options);
        Accounts = new AccountsApi(this);
        Admin = new AdminApi(this);
        Announcements = new AnnouncementsApi(this);
        AnnualReports = new AnnualReportsApi(this);
        Blocks = new BlocksApi(this);
        Chats = new ChatsApi(this);
        Collections = new CollectionsApi(this);
        Conversations = new ConversationsApi(this);
        Directory = new DirectoryApi(this);
        DomainBlocks = new DomainBlocksApi(this);
        FeaturedTags = new FeaturedTagsApi(this);
        Filters = new FiltersApi(this);
        FollowRequests = new FollowRequestsApi(this);
        GroupedNotifications = new GroupedNotificationsApi(this);
        Instance = new InstanceApi(this);
        InteractionPolicies = new InteractionPoliciesApi(this);
        InteractionRequests = new InteractionRequestsApi(this);
        LegacyFilters = new LegacyFiltersApi(this);
        Lists = new ListsApi(this);
        Markers = new MarkersApi(this);
        Media = new MediaApi(this);
        Mutes = new MutesApi(this);
        Notifications = new NotificationsApi(this);
        Polls = new PollsApi(this);
        Profile = new ProfileApi(this);
        Push = new PushApi(this);
        Reactions = new ReactionsApi(this);
        Reports = new ReportsApi(this);
        ScheduledStatuses = new ScheduledStatusesApi(this);
        Search = new SearchApi(this);
        Statuses = new StatusesApi(this);
        Streaming = new StreamingApi(this);
        Suggestions = new SuggestionsApi(this);
        Tags = new TagsApi(this);
        Timelines = new TimelinesApi(this);
        Trends = new TrendsApi(this);
        server = Options.Server;
    }

    /// <summary>
    /// Gets the accounts API: the signed-in user's own account, other accounts, and the
    /// relationships between them.
    /// </summary>
    public AccountsApi Accounts { get; }

    /// <summary>
    /// Gets the moderation (admin) API, for the server's moderators and administrators: its
    /// accounts and its reports, each group under its own property. Every call needs an
    /// <c>admin:</c> scope and a role with the permission; a user without it gets a
    /// <see cref="MastodonForbiddenException"/>.
    /// </summary>
    public AdminApi Admin { get; }

    /// <summary>
    /// Gets the announcements API: what the server's administrators publish to its users, marking
    /// one read, and reacting to one with an emoji. Mastodon 3.1
    /// (<see cref="ServerFeature.Announcements"/>).
    /// </summary>
    public AnnouncementsApi Announcements { get; }

    /// <summary>
    /// Gets the annual reports API (Wrapstodon): a summary of the user's year, offered in
    /// December. Mastodon 4.3 (<see cref="ServerFeature.AnnualReports"/>).
    /// </summary>
    public AnnualReportsApi AnnualReports { get; }

    /// <summary>
    /// Gets the blocks API: the accounts the user blocks, a page at a time. Blocking one is
    /// <see cref="AccountsApi.BlockAsync"/>.
    /// </summary>
    public BlocksApi Blocks { get; }

    /// <summary>
    /// Gets Pleroma's chats API: private one-to-one messages with another account, apart from
    /// posts. Pleroma's, not Mastodon's; Akkoma removed them (<see cref="ServerFeature.Chats"/>).
    /// </summary>
    public ChatsApi Chats { get; }

    /// <summary>
    /// Gets the collections API: named groups of accounts a user recommends others follow, the
    /// accounts in them, and leaving another user's collection. Mastodon 4.6
    /// (<see cref="ServerFeature.Collections"/>).
    /// </summary>
    public CollectionsApi Collections { get; }

    /// <summary>
    /// Gets the conversations API: the user's private mentions (direct messages), grouped by the
    /// accounts taking part. Mastodon 2.6 (<see cref="ServerFeature.Conversations"/>).
    /// </summary>
    public ConversationsApi Conversations { get; }

    /// <summary>
    /// Gets the directory API: the profile directory, the accounts that chose to be listed.
    /// Mastodon 3.0 (<see cref="ServerFeature.Directory"/>).
    /// </summary>
    public DirectoryApi Directory { get; }

    /// <summary>
    /// Gets the domain blocks API: the servers the user blocks, blocking one and unblocking one.
    /// </summary>
    public DomainBlocksApi DomainBlocks { get; }

    /// <summary>
    /// Gets the featured tags API: the hashtags the user features on their profile, featuring one
    /// and removing one, and the server's suggestions. Mastodon 3.0
    /// (<see cref="ServerFeature.FeaturedTags"/>).
    /// </summary>
    public FeaturedTagsApi FeaturedTags { get; }

    /// <summary>
    /// Gets the filters API (filters v2): the user's filters, their keywords and the statuses they
    /// match, which the server applies to timelines and notifications. Mastodon 4.0
    /// (<see cref="ServerFeature.FiltersV2"/>); on a server without them,
    /// <see cref="LegacyFilters"/>.
    /// </summary>
    public FiltersApi Filters { get; }

    /// <summary>
    /// Gets the follow requests API: the accounts asking to follow the user, accepting and
    /// rejecting each.
    /// </summary>
    public FollowRequestsApi FollowRequests { get; }

    /// <summary>
    /// Gets the grouped notifications API: the user's notifications grouped by the server, on
    /// Mastodon 4.3 and Pleroma 2.11 and later (<see cref="ServerFeature.GroupedNotifications"/>).
    /// </summary>
    public GroupedNotificationsApi GroupedNotifications { get; }

    /// <summary>
    /// Gets the instance API: the server's instance document, rules, custom emoji, published
    /// moderation, policies, languages and activity.
    /// </summary>
    public InstanceApi Instance { get; }

    /// <summary>
    /// Gets GoToSocial's interaction policies API: the user's default policy, for each visibility,
    /// of who may favorite, reply to and reblog a new post. GoToSocial's, not Mastodon's
    /// (<see cref="ServerFeature.InteractionPolicies"/>); a post's own policy is
    /// <see cref="Models.Status.InteractionPolicy"/>.
    /// </summary>
    public InteractionPoliciesApi InteractionPolicies { get; }

    /// <summary>
    /// Gets GoToSocial's interaction requests API: the favorites, replies and reblogs of the user's
    /// posts that their interaction policies hold for the user's approval, and accepting or
    /// rejecting each. GoToSocial's, not Mastodon's (<see cref="ServerFeature.InteractionPolicies"/>).
    /// </summary>
    public InteractionRequestsApi InteractionRequests { get; }

    /// <summary>
    /// Gets the v1 filters API: the older filters, one word or phrase each, which the client
    /// applies itself, for servers without filters v2 (<see cref="ServerFeature.FiltersV2"/>
    /// unsupported, <see cref="ServerFeature.FiltersV1"/> supported).
    /// </summary>
    public LegacyFiltersApi LegacyFilters { get; }

    /// <summary>
    /// Gets the lists API: the user's lists of followed accounts (custom feeds, in Mastodon 5.0's
    /// interface), their settings and their members. A list's timeline is
    /// <see cref="TimelinesApi.GetListAsync"/>.
    /// </summary>
    public ListsApi Lists { get; }

    /// <summary>
    /// Gets the markers API: where the user stopped reading the home timeline and the
    /// notifications, shared between the user's clients. Mastodon 3.0
    /// (<see cref="ServerFeature.Markers"/>).
    /// </summary>
    public MarkersApi Markers { get; }

    /// <summary>
    /// Gets the media API: uploading images, videos, animations and audio to attach to a status,
    /// waiting for the server to process them, and describing, reading or deleting an upload
    /// before it is attached.
    /// </summary>
    public MediaApi Media { get; }

    /// <summary>
    /// Gets the mutes API: the accounts the user mutes, a page at a time, with when each mute
    /// ends. Muting one is <see cref="AccountsApi.MuteAsync"/>.
    /// </summary>
    public MutesApi Mutes { get; }

    /// <summary>
    /// Gets the notifications API: the user's notifications one by one, on every server, and
    /// their unread count.
    /// </summary>
    public NotificationsApi Notifications { get; }

    /// <summary>
    /// Gets the polls API: reading a poll and voting in it. Mastodon 2.8
    /// (<see cref="ServerFeature.Polls"/>).
    /// </summary>
    public PollsApi Polls { get; }

    /// <summary>
    /// Gets the profile API: the user's profile as written, for a profile editor, changing it,
    /// and removing the avatar or the header image. Reading and changing it need Mastodon 4.6
    /// (<see cref="ServerFeature.ProfileApi"/>); elsewhere, <see cref="AccountsApi.UpdateCredentialsAsync"/>
    /// changes the profile.
    /// </summary>
    public ProfileApi Profile { get; }

    /// <summary>
    /// Gets the Web Push API: the token's push subscription, for an application with an endpoint
    /// that receives pushes (a mobile app, or a relay a desktop application polls). Mastodon 2.4
    /// (<see cref="ServerFeature.WebPush"/>). A desktop application that stays connected uses
    /// <see cref="Streaming"/> instead.
    /// </summary>
    public PushApi Push { get; }

    /// <summary>
    /// Gets the emoji reactions API: reacting to a status with an emoji, taking the reaction back,
    /// and who reacted with what, on the servers that have reactions on posts (Akkoma, Pleroma,
    /// Mitra, Fedibird, Iceshrimp.NET, Sharkey, Firefish; <see cref="ServerFeature.EmojiReactions"/>),
    /// through each one's own paths. Not Mastodon's; a status's reactions are
    /// <see cref="Models.Status.EmojiReactions"/>.
    /// </summary>
    public ReactionsApi Reactions { get; }

    /// <summary>
    /// Gets the reports API: reporting an account, and some of its posts, to the server's
    /// moderators.
    /// </summary>
    public ReportsApi Reports { get; }

    /// <summary>
    /// Gets the scheduled statuses API: the user's statuses waiting to be posted, moving one to
    /// another time and canceling one. Mastodon 2.7 (<see cref="ServerFeature.ScheduledStatuses"/>).
    /// </summary>
    public ScheduledStatusesApi ScheduledStatuses { get; }

    /// <summary>
    /// Gets the search API: searching the server for accounts, statuses and hashtags at once,
    /// paged by offset.
    /// </summary>
    public SearchApi Search { get; }

    /// <summary>
    /// Gets the statuses API: reading, posting and scheduling statuses, editing them, their history
    /// and source, deleting them, reblogging, favoriting, bookmarking and pinning them, muting
    /// their conversation, translating them, their quotes and quote policy, who reblogged or
    /// favorited one, and a status's thread.
    /// </summary>
    public StatusesApi Statuses { get; }

    /// <summary>
    /// Gets the streaming API: a connection that delivers new posts, notifications, deletions and
    /// edits as they happen, over a WebSocket, and keeps itself connected.
    /// </summary>
    public StreamingApi Streaming { get; }

    /// <summary>
    /// Gets the suggestions API: the accounts the server suggests the user follow, with why
    /// (Mastodon 3.4, <see cref="ServerFeature.SuggestionsV2"/>), and removing one.
    /// </summary>
    public SuggestionsApi Suggestions { get; }

    /// <summary>
    /// Gets the tags API: reading a hashtag, following and unfollowing it (Mastodon 4.0,
    /// <see cref="ServerFeature.FollowedTags"/>), the hashtags the user follows, and featuring one
    /// by its name (Mastodon 4.4, <see cref="ServerFeature.FeatureTagsByName"/>).
    /// </summary>
    public TagsApi Tags { get; }

    /// <summary>
    /// Gets the timelines API: the home, public, hashtag, list and link timelines, and the user's
    /// favorites and bookmarks.
    /// </summary>
    public TimelinesApi Timelines { get; }

    /// <summary>
    /// Gets the trends API: the hashtags, statuses and links trending on the server.
    /// </summary>
    public TrendsApi Trends { get; }

    /// <summary>
    /// Gets the server the client talks to: <see cref="MastodonClientOptions.Server"/>, or what
    /// <see cref="GetServerAsync"/> detected; <see langword="null"/> before either.
    /// </summary>
    public ServerInfo? Server => Volatile.Read(ref server);

    /// <summary>
    /// Gets the server's address: the scheme, host and port the client sends its requests to.
    /// </summary>
    public Uri BaseUri { get; }

    /// <summary>
    /// Gets whether the client has an access token. Without one, it makes anonymous calls.
    /// </summary>
    public bool HasAccessToken { get; }

    /// <summary>
    /// Gets the rate-limit headers of the latest response that carried them, success or not, or
    /// <see langword="null"/> before the first such response.
    /// </summary>
    public RateLimitStatus? LastRateLimit => Http.LastRateLimit;

    internal MastodonClientOptions Options { get; }

    /// <summary>
    /// Gets the server the client talks to: <see cref="MastodonClientOptions.Server"/> when it was
    /// given, otherwise the server detected at <see cref="BaseUri"/> on the first call, which the
    /// client keeps. However many calls race for it, the server is detected once; a failed
    /// detection is not kept, so the next call tries again. Members whose request differs between
    /// servers call it.
    /// </summary>
    /// <param name="cancellationToken">
    /// Stops this call waiting; a detection that other calls wait for goes on.
    /// </param>
    /// <returns>The server.</returns>
    /// <exception cref="MastodonException">Detection failed (see <see cref="ServerDetector.DetectAsync"/>).</exception>
    public async Task<ServerInfo> GetServerAsync(CancellationToken cancellationToken = default) {
        if (Volatile.Read(ref server) is { } known) {
            return known;
        }

        Task<ServerInfo> task;

        lock (detectionGate) {
            task = detection ??= DetectServerAsync();
        }

        try {
            return await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        } catch when (task.IsFaulted || task.IsCanceled) {
            // A failure is not kept: the next call detects again.
            lock (detectionGate) {
                if (detection == task) {
                    detection = null;
                }
            }

            throw;
        }
    }

    internal MastodonHttp Http { get; }

    /// <summary>
    /// Gets the server for a request that differs between servers, or <see langword="null"/> when
    /// it cannot be detected, which is logged once here as a warning: the caller then sends
    /// Mastodon's own request (<paramref name="fallback"/> says which, for the log).
    /// </summary>
    internal async Task<ServerInfo?> TryGetServerAsync(string fallback, CancellationToken cancellationToken) {
        try {
            return await GetServerAsync(cancellationToken).ConfigureAwait(false);
        } catch (MastodonException exception) {
            if (Options.LoggerFactory?.CreateLogger<MastodonClient>() is { } logger) {
                LogDetectionFailed(logger, fallback, exception);
            }

            return null;
        }
    }

    private async Task<ServerInfo> DetectServerAsync() {
        // Not the first caller's token: other calls may wait for this detection.
        var detected = await new ServerDetector(Options)
            .DetectAsync(BaseUri.AbsoluteUri, CancellationToken.None)
            .ConfigureAwait(false);

        Volatile.Write(ref server, detected);

        return detected;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not detect the server; {Fallback}")]
    private static partial void LogDetectionFailed(ILogger logger, string fallback, Exception exception);

    internal static Uri NormalizeBaseUri(Uri baseUri) {
        if (!baseUri.IsAbsoluteUri || (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp)) {
            throw new ArgumentException("The server address must be an absolute http or https URI.", nameof(baseUri));
        }

        return new Uri(baseUri.GetLeftPart(UriPartial.Authority) + "/");
    }
}
