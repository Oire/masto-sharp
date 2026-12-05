namespace Oire.MastoSharp.Servers;

/// <summary>
/// A feature some servers support and others do not, which a member of the library names in its
/// documentation when it needs one. Each Mastodon feature gives the version that added it (and,
/// since Mastodon 4.3, the API version); the other servers' support comes from their own
/// documentation.
/// </summary>
public enum ServerFeature {
    /// <summary>Direct conversations (<c>/api/v1/conversations</c>). Mastodon 2.6.0.</summary>
    Conversations,

    /// <summary>Scheduled posts (<c>scheduled_at</c>, <c>/api/v1/scheduled_statuses</c>). Mastodon 2.7.0.</summary>
    ScheduledStatuses,

    /// <summary>Polls. Mastodon 2.8.0.</summary>
    Polls,

    /// <summary>Timeline read markers (<c>/api/v1/markers</c>). Mastodon 3.0.0.</summary>
    Markers,

    /// <summary>The profile directory (<c>/api/v1/directory</c>). Mastodon 3.0.0.</summary>
    Directory,

    /// <summary>Featured hashtags on profiles. Mastodon 3.0.0.</summary>
    FeaturedTags,

    /// <summary>Bookmarks (saved posts in Mastodon 5.0's interface). Mastodon 3.1.0.</summary>
    Bookmarks,

    /// <summary>Asynchronous media upload (<c>/api/v2/media</c>). Mastodon 3.1.3.</summary>
    MediaV2,

    /// <summary>Private notes on accounts. Mastodon 3.2.0.</summary>
    AccountNotes,

    /// <summary>Mutes that expire (<c>duration</c>). Mastodon 3.3.0.</summary>
    MuteDuration,

    /// <summary>Notifications of an account's new posts (<c>notify</c> on follow). Mastodon 3.3.0.</summary>
    FollowNotify,

    /// <summary>Several streams over one WebSocket. Mastodon 3.3.0.</summary>
    StreamingMultiplex,

    /// <summary>Looking up an account by its handle (<c>/api/v1/accounts/lookup</c>). Mastodon 3.4.0.</summary>
    AccountLookup,

    /// <summary>Follow suggestions with their sources (<c>/api/v2/suggestions</c>). Mastodon 3.4.0.</summary>
    SuggestionsV2,

    /// <summary>Editing posts, and their edit history. Mastodon 3.5.0.</summary>
    Edit,

    /// <summary>Followers in common (<c>/api/v1/accounts/familiar_followers</c>). Mastodon 3.5.0.</summary>
    FamiliarFollowers,

    /// <summary>Removing an account from the user's followers. Mastodon 3.5.0.</summary>
    RemoveFromFollowers,

    /// <summary>Trending posts and links. Mastodon 3.5.0.</summary>
    TrendingStatusesAndLinks,

    /// <summary>The instance document v2 (<c>/api/v2/instance</c>). Mastodon 4.0.0.</summary>
    InstanceV2,

    /// <summary>Filters v2 (<c>/api/v2/filters</c>). Mastodon 4.0.0.</summary>
    FiltersV2,

    /// <summary>Translating posts. Mastodon 4.0.0.</summary>
    Translation,

    /// <summary>Following hashtags. Mastodon 4.0.0.</summary>
    FollowedTags,

    /// <summary>Following an account only in some languages (<c>languages</c> on follow). Mastodon 4.0.0.</summary>
    FollowLanguages,

    /// <summary>Exclusive lists, whose members leave the home timeline. Mastodon 4.2.0.</summary>
    ExclusiveLists,

    /// <summary>
    /// Grouped notifications (<c>/api/v2/notifications</c>). Mastodon 4.3.0, Pleroma 2.11.0.
    /// </summary>
    GroupedNotifications,

    /// <summary>The notification policy and filtered notification requests. Mastodon 4.3.0.</summary>
    NotificationPolicy,

    /// <summary>The unread notification count. Mastodon 4.3.0.</summary>
    UnreadCount,

    /// <summary>Fetching several accounts or posts in one request. Mastodon 4.3.0.</summary>
    MultipleAccountsAndStatuses,

    /// <summary>The timeline of posts about a trending link. Mastodon 4.3.0.</summary>
    LinkTimeline,

    /// <summary>
    /// The OAuth authorization server metadata (<c>/.well-known/oauth-authorization-server</c>).
    /// Mastodon 4.3.0.
    /// </summary>
    AuthorizationServerMetadata,

    /// <summary>Reading quotes (<c>quote</c> on a post). Mastodon 4.4.0.</summary>
    QuotesRead,

    /// <summary>Endorsed (featured) accounts on profiles. Mastodon 4.4.0.</summary>
    Endorsements,

    /// <summary>Featuring and unfeaturing a hashtag by its name. Mastodon 4.4.0.</summary>
    FeatureTagsByName,

    /// <summary>Filters that blur instead of hiding or warning. Mastodon 4.4.0.</summary>
    FilterBlur,

    /// <summary>Deleting an unattached media upload. Mastodon 4.4.0.</summary>
    DeleteMedia,

    /// <summary>
    /// The OpenID Connect user information endpoint (<c>/oauth/userinfo</c>) and the
    /// <c>profile</c> scope's claims. Mastodon 4.4.0.
    /// </summary>
    OAuthUserInfo,

    /// <summary>
    /// Posting quotes, the quote policy, listing and revoking quotes. Mastodon 4.5.0 (API version 7).
    /// </summary>
    QuotesWrite,

    /// <summary>A thread's context that refreshes remote replies asynchronously. Mastodon 4.5.0.</summary>
    ContextAsyncRefresh,

    /// <summary>The profile API (<c>/api/v1/profile</c>). Mastodon 4.6.0.</summary>
    ProfileApi,

    /// <summary>
    /// The notification types a client supports (<c>supported_types[]</c>) and the
    /// <c>fallback</c> attribute. Mastodon 4.6.0.
    /// </summary>
    NotificationSupportedTypes,

    /// <summary>Leaving direct posts out of an account's posts. Mastodon 4.6.0 (API version 10).</summary>
    ExcludeDirect,

    /// <summary>Generating an annual report on request. Mastodon 4.6.0 (API version 8).</summary>
    AnnualReportGeneration,

    /// <summary>Collections. Mastodon 4.6.0 (API version 10).</summary>
    Collections,

    /// <summary>Descriptions of the avatar and the header image. Mastodon 4.6.1 (API version 11).</summary>
    ImageDescriptions,

    /// <summary>
    /// The home timeline's filters (<c>exclude_direct</c>, <c>exclude_reblogs</c>,
    /// <c>exclude_quotes</c>, <c>exclude_replies</c>). Mastodon 5.0.0 (API version 12).
    /// </summary>
    HomeTimelineFilters,

    /// <summary>
    /// Signing up through OAuth (<c>prompt=create</c> and <c>invite_code</c>). Mastodon 5.0.0
    /// (API version 12).
    /// </summary>
    OAuthSignUp,

    /// <summary>
    /// The state of an account that cannot use the API yet (<c>allow_nonfunctional</c>). Mastodon
    /// 5.0.0 (API version 12).
    /// </summary>
    AccountState,

    /// <summary>Announcements that may turn reactions off. Mastodon 5.0.0 (API version 12).</summary>
    AnnouncementReactionsSwitch,

    /// <summary>
    /// The admin server checks (<c>/api/v2/admin/server_checks</c>). Mastodon 5.0.0 (API version 12).
    /// </summary>
    AdminServerChecks,

    /// <summary>Web Push subscriptions. Mastodon 2.4.0.</summary>
    WebPush,

    /// <summary>Announcements. Mastodon 3.1.0.</summary>
    Announcements,

    /// <summary>Annual reports. Mastodon 4.3.0.</summary>
    AnnualReports,

    /// <summary>
    /// Filters v1 (<c>/api/v1/filters</c>), which every Mastodon version still serves; unsupported
    /// on a server that has only filters v2.
    /// </summary>
    FiltersV1,

    /// <summary>The admin accounts API. Mastodon 2.9.1.</summary>
    AdminAccounts,

    /// <summary>The admin reports API. Mastodon 2.9.1.</summary>
    AdminReports,

    /// <summary>The admin domain blocks API. Mastodon 4.0.0.</summary>
    AdminDomainBlocks,

    /// <summary>The admin domain allows API. Mastodon 4.0.0.</summary>
    AdminDomainAllows,

    /// <summary>The admin e-mail domain blocks API. Mastodon 4.0.0.</summary>
    AdminEmailDomainBlocks,

    /// <summary>The admin IP blocks API. Mastodon 4.0.0.</summary>
    AdminIpBlocks,

    /// <summary>The admin canonical e-mail blocks API. Mastodon 4.0.0.</summary>
    AdminCanonicalEmailBlocks,

    /// <summary>
    /// The admin trends API: the trending links, statuses and hashtags, those waiting for review
    /// included. Mastodon 3.5.0.
    /// </summary>
    AdminTrends,

    /// <summary>The admin hashtags API. Mastodon 4.2.0.</summary>
    AdminTags,

    /// <summary>The admin metrics (measures and dimensions) API. Mastodon 3.5.0.</summary>
    AdminMetrics,

    /// <summary>The admin retention API. Mastodon 3.5.0.</summary>
    AdminRetention,

    /// <summary>
    /// Emoji reactions on posts (Akkoma, Pleroma, Mitra, Fedibird, Iceshrimp.NET, Sharkey and
    /// others), not Mastodon's: <see cref="Models.Status.EmojiReactions"/> and
    /// <see cref="Extensions.ReactionsApi"/>.
    /// </summary>
    EmojiReactions,

    /// <summary>
    /// Pleroma's chats, not Mastodon's (Akkoma removed them in its 2022.08 release):
    /// <see cref="Extensions.ChatsApi"/>, <see cref="Models.NotificationType.PleromaChatMention"/>
    /// and <see cref="Extensions.ChatUpdateEvent"/>.
    /// </summary>
    Chats,

    /// <summary>
    /// Akkoma's bubble timeline, not Mastodon's: <see cref="Api.TimelinesApi.GetBubbleAsync"/>.
    /// </summary>
    BubbleTimeline,

    /// <summary>
    /// Posts that stay on their server, not Mastodon's: glitch-soc's, Hometown's and GoToSocial's
    /// <c>local_only</c> (<see cref="Api.PostStatusParameters.LocalOnly"/>), and Akkoma's and
    /// Pleroma's <c>local</c> visibility (<see cref="Models.StatusVisibility.Local"/>); a post's is
    /// <see cref="Models.Status.LocalOnly"/>.
    /// </summary>
    LocalOnlyPosts,

    /// <summary>
    /// Posts that delete themselves after a time, Akkoma's, Pleroma's and Fedibird's, not Mastodon's:
    /// <see cref="Api.PostStatusParameters.ExpiresIn"/> and <see cref="Models.Status.ExpiresAt"/>.
    /// </summary>
    ExpiringPosts,

    /// <summary>
    /// GoToSocial's interaction policies, not Mastodon's: <see cref="Models.Status.InteractionPolicy"/>,
    /// <see cref="Api.PostStatusParameters.InteractionPolicy"/>,
    /// <see cref="Extensions.InteractionPoliciesApi"/> and <see cref="Extensions.InteractionRequestsApi"/>.
    /// </summary>
    InteractionPolicies,

    /// <summary>
    /// Posting in formats other than plain text (Markdown, HTML), as the server's instance document
    /// lists them.
    /// </summary>
    PostFormats,

    /// <summary>
    /// Web Push encrypted as RFC 8291 says (<c>aes128gcm</c>), asked for with
    /// <c>subscription[standard]</c>; older servers use the draft's <c>aesgcm</c>. Mastodon 4.4.0.
    /// </summary>
    StandardWebPush,

    /// <summary>
    /// The admin account list v2 (<c>GET /api/v2/admin/accounts</c>), with its <c>origin</c>,
    /// <c>status</c> and <c>permissions</c> filters. Mastodon 3.5.0.
    /// </summary>
    AdminAccountsV2,

    /// <summary>
    /// The <c>unresolved</c> filter of the admin report list, which with <c>resolved</c> reads every
    /// report. Mastodon 4.6.0 (API version 10).
    /// </summary>
    AdminReportsUnresolvedFilter,

    /// <summary>
    /// Allowing and refusing trending links, statuses and hashtags, and the link publishers, in the
    /// admin trends API. Mastodon 4.2.0.
    /// </summary>
    AdminTrendsReview,
}
