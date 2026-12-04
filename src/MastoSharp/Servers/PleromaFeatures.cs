namespace Oire.MastoSharp.Servers;

/// <summary>Pleroma's features, by the version its NodeInfo reports (<c>2.12.0</c>).</summary>
/// <remarks>
/// Sources, read on 2026-12-04 from the official GitHub mirror <c>pleroma-social/pleroma</c>
/// (<c>git.pleroma.social</c> answered automated reads with 404): <c>CHANGELOG.md</c> and
/// <c>lib/pleroma/web/router.ex</c> at every release tag from <c>v1.0.0</c> to <c>v2.12.0</c> and on
/// <c>develop</c>, the API specification under <c>lib/pleroma/web/api_spec/operations/</c>,
/// <c>StatusView</c>, the streaming <c>WebsocketHandler</c>, and the <i>Differences in Mastodon
/// API responses</i> page (<c>docs-develop.pleroma.social</c>). Where the changelog does not name
/// the release that added a route, it is the first tag whose router has it. Releases before 1.0.0
/// were not read, so what 1.0.0 already had is known only from there on. A feature Pleroma has
/// only in part, or only on <c>develop</c> after its latest release, is left unknown. The tag
/// <c>v3.0.0</c> in the mirror is Akkoma's first release, not Pleroma's.
/// </remarks>
internal static class PleromaFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // The router at v1.0.0, the first release read, already has them.
            [ServerFeature.Conversations] = FeatureGate.KnownIn(1, 0, 0),
            [ServerFeature.Bookmarks] = FeatureGate.KnownIn(1, 0, 0),
            [ServerFeature.WebPush] = FeatureGate.KnownIn(1, 0, 0),
            [ServerFeature.FiltersV1] = FeatureGate.KnownIn(1, 0, 0),

            // CHANGELOG 1.0.0: "Mastodon API: Scheduled statuses", "Mastodon API: Polls".
            [ServerFeature.ScheduledStatuses] = FeatureGate.Since(1, 0, 0),
            [ServerFeature.Polls] = FeatureGate.Since(1, 0, 0),

            // CHANGELOG 1.1.0: expires_in on posting, pleroma.expires_at on a status.
            [ServerFeature.ExpiringPosts] = FeatureGate.Since(1, 1, 0),

            // CHANGELOG 2.0.0: "Add /api/v1/markers", "Pleroma API: Add Emoji reactions".
            [ServerFeature.Markers] = FeatureGate.Since(2, 0, 0),
            [ServerFeature.EmojiReactions] = FeatureGate.Since(2, 0, 0),

            // The router: POST /api/v2/media first at v2.1.0.
            [ServerFeature.MediaV2] = FeatureGate.Since(2, 1, 0),

            // CHANGELOG 2.1.0 added chats; 2.3.0 the paged GET /api/v2/pleroma/chats, which
            // Chats.GetAllAsync reads. 2.11.0 lets an administrator turn chats off.
            [ServerFeature.Chats] = FeatureGate.Since(2, 3, 0),

            // CHANGELOG 2.3.0: "Support for local-only statuses" (the local visibility).
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Since(2, 3, 0),

            // CHANGELOG 2.5.0: the profile directory, accounts/lookup, suggestions v2. The router
            // and the API specification: notes, removing followers, editing with its history,
            // announcements, a mute's duration and notify on follow are first at v2.5.0.
            [ServerFeature.Directory] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.AccountLookup] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.SuggestionsV2] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.AccountNotes] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.Edit] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.Announcements] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.MuteDuration] = FeatureGate.Since(2, 5, 0),
            [ServerFeature.FollowNotify] = FeatureGate.Since(2, 5, 0),

            // CHANGELOG 2.6.0: "Add unified streaming endpoint" (subscribe and unsubscribe on one
            // socket), and quotes, in pleroma.quote, which Status.Quote reads (2.12.0 added
            // Mastodon's quote).
            [ServerFeature.StreamingMultiplex] = FeatureGate.Since(2, 6, 0),
            [ServerFeature.QuotesRead] = FeatureGate.Since(2, 6, 0),

            // CHANGELOG 2.7.0: familiar_followers, /api/v2/instance.
            [ServerFeature.FamiliarFollowers] = FeatureGate.Since(2, 7, 0),
            [ServerFeature.InstanceV2] = FeatureGate.Since(2, 7, 0),

            // CHANGELOG 2.9.0: "Hashtag following".
            [ServerFeature.FollowedTags] = FeatureGate.Since(2, 9, 0),

            // CHANGELOG 2.10: translation on Mastodon's paths, Mastodon's endorsement API.
            [ServerFeature.Translation] = FeatureGate.Since(2, 10, 0),
            [ServerFeature.Endorsements] = FeatureGate.Since(2, 10, 0),

            // CHANGELOG 2.10.1: lists' exclusive, avatar_description and header_description in
            // Mastodon's form.
            [ServerFeature.ExclusiveLists] = FeatureGate.Since(2, 10, 1),
            [ServerFeature.ImageDescriptions] = FeatureGate.Since(2, 10, 1),

            // CHANGELOG 2.11.0: grouped notifications under /api/v2/notifications, and "the basics
            // of Mastodon admin API": /api/v2/admin/accounts and the reports' unresolved filter.
            [ServerFeature.GroupedNotifications] = FeatureGate.Since(2, 11, 0),
            [ServerFeature.AdminAccountsV2] = FeatureGate.Since(2, 11, 0),
            [ServerFeature.AdminReportsUnresolvedFilter] = FeatureGate.Since(2, 11, 0),

            // Not implemented, by the Differences page: featured hashtags (404) and trends (an
            // empty list).
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Never,

            // Not in the router, the API specification or the OAuth controller at v2.12.0: only
            // filters v1; /.well-known has host-meta, WebFinger and NodeInfo; no /oauth/userinfo
            // (the router says to use verify_credentials).
            [ServerFeature.FiltersV2] = FeatureGate.Never,
            [ServerFeature.FilterBlur] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,
            [ServerFeature.ProfileApi] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.ExcludeDirect] = FeatureGate.Never,
            [ServerFeature.AnnualReports] = FeatureGate.Never,
            [ServerFeature.AnnualReportGeneration] = FeatureGate.Never,
            [ServerFeature.Collections] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.OAuthSignUp] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Mastodon's admin API at v2.12.0 has only accounts and reports; the rest is Pleroma's
            // own, under /api/v1/pleroma/admin.
            [ServerFeature.AdminDomainBlocks] = FeatureGate.Never,
            [ServerFeature.AdminDomainAllows] = FeatureGate.Never,
            [ServerFeature.AdminEmailDomainBlocks] = FeatureGate.Never,
            [ServerFeature.AdminIpBlocks] = FeatureGate.Never,
            [ServerFeature.AdminCanonicalEmailBlocks] = FeatureGate.Never,
            [ServerFeature.AdminTrends] = FeatureGate.Never,
            [ServerFeature.AdminTrendsReview] = FeatureGate.Never,
            [ServerFeature.AdminTags] = FeatureGate.Never,
            [ServerFeature.AdminMetrics] = FeatureGate.Never,
            [ServerFeature.AdminRetention] = FeatureGate.Never,

            // Left unknown: UnreadCount (only /api/v2/notifications/unread_count, 2.11.0, not
            // v1's); MultipleAccountsAndStatuses (statuses only); QuotesWrite (quoted_status_id and
            // the quotes list since 2.10.0, but no quote policy or revocation); AdminAccounts
            // (2.11.0, without unsilence, unsuspend and unsensitive) and AdminReports (2.11.0,
            // without updating a report); DeleteMedia (only on develop after 2.12.0).
        };
}
