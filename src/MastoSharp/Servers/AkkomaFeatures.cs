namespace Oire.MastoSharp.Servers;

/// <summary>
/// Akkoma's features, by the version its NodeInfo reports (<c>3.20.1</c>, or a git-describe build
/// such as <c>3.15.2-12-gabc1234-develop</c>), not its release's calendar name (2026.08 is 3.20).
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from the GitHub mirror <c>external-mirrors/akkoma</c> (akkoma.dev
/// refuses automated reads; <c>animeavi/pleroma</c>, read for earlier tasks, has stopped at 3.15.2):
/// <c>CHANGELOG.md</c> (whose headings name both the calendar release and the version),
/// <c>lib/pleroma/web/router.ex</c> at every release tag from <c>v3.0.0</c> to <c>v3.20.1</c>, the
/// API specification under <c>lib/pleroma/web/api_spec/operations/</c>, <c>StatusView</c> and the
/// streaming <c>WebsocketHandler</c>; and the <i>Differences in Mastodon API responses</i> and
/// <i>Akkoma API</i> pages (<c>docs.akkoma.dev/stable/</c>). 3.0.0 (2022.07) is Akkoma's first
/// release, so what it already had, from Pleroma, is on every Akkoma. Where the changelog does not
/// name the release that added a route, it is the first tag whose router has it. A feature Akkoma
/// has only in part is left unknown, except streaming on one socket, which is of no use without a
/// way to end a subscription.
/// </remarks>
internal static class AkkomaFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // In the router or the API specification of v3.0.0, the first release.
            [ServerFeature.Conversations] = FeatureGate.Always,
            [ServerFeature.ScheduledStatuses] = FeatureGate.Always,
            [ServerFeature.Polls] = FeatureGate.Always,
            [ServerFeature.Markers] = FeatureGate.Always,
            [ServerFeature.Directory] = FeatureGate.Always,
            [ServerFeature.Bookmarks] = FeatureGate.Always,
            [ServerFeature.MediaV2] = FeatureGate.Always,
            [ServerFeature.AccountNotes] = FeatureGate.Always,
            [ServerFeature.FollowNotify] = FeatureGate.Always,
            [ServerFeature.AccountLookup] = FeatureGate.Always,
            [ServerFeature.SuggestionsV2] = FeatureGate.Always,
            [ServerFeature.WebPush] = FeatureGate.Always,
            [ServerFeature.FiltersV1] = FeatureGate.Always,
            [ServerFeature.EmojiReactions] = FeatureGate.Always,

            // The local visibility, and expires_in on posting with pleroma.expires_at on a status.
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Always,
            [ServerFeature.ExpiringPosts] = FeatureGate.Always,

            // CHANGELOG 2022.08 (3.1.0) removed chats ("they were half-baked"); v3.0.0's router had them.
            [ServerFeature.Chats] = FeatureGate.RemovedIn(3, 1, 0),

            // The router: GET /api/v1/timelines/bubble and the announcements first at v3.1.0.
            [ServerFeature.BubbleTimeline] = FeatureGate.Since(3, 1, 0),
            [ServerFeature.Announcements] = FeatureGate.Since(3, 1, 0),

            // CHANGELOG 2022.08 (3.1.0): quote posting; the quote is read by Status.Quote (2026.03,
            // 3.18.0, added Mastodon's form).
            [ServerFeature.QuotesRead] = FeatureGate.Since(3, 1, 0),

            // CHANGELOG 2022.09 (3.2.0): "ability to edit posts".
            [ServerFeature.Edit] = FeatureGate.Since(3, 2, 0),

            // CHANGELOG 2022.11 (3.4.0): removing followers without a block.
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Since(3, 4, 0),

            // CHANGELOG 2023.02 (3.6.0): the followed hashtag list (following came in 3.5.0).
            [ServerFeature.FollowedTags] = FeatureGate.Since(3, 6, 0),

            // CHANGELOG 2025.12 (3.17.0): a mute's duration.
            [ServerFeature.MuteDuration] = FeatureGate.Since(3, 17, 0),

            // CHANGELOG 2026.03 (3.18.0): Mastodon's translation endpoints (Akkoma's own, since
            // 3.2.0, are on other paths).
            [ServerFeature.Translation] = FeatureGate.Since(3, 18, 0),

            // CHANGELOG 2026.05 (3.19.0): lists' exclusive, avatar_description and header_description.
            [ServerFeature.ExclusiveLists] = FeatureGate.Since(3, 19, 0),
            [ServerFeature.ImageDescriptions] = FeatureGate.Since(3, 19, 0),

            // Not implemented, by the Differences page: featured hashtags (404), trends (an empty
            // list), endorsements (an empty list).
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,

            // The streaming WebsocketHandler: the shared socket takes subscribe since 3.2.0 (2022.09)
            // but never unsubscribe, so a stream once subscribed there cannot be ended. Unsupported,
            // so MultiplexMode.Auto opens one socket per stream (?stream=), which every release takes.
            [ServerFeature.StreamingMultiplex] = FeatureGate.Never,

            // Not in the router or the API specification at v3.20.1: no /api/v2/instance (the v2
            // scope has search, media and suggestions), only filters v1, no unread_count, no
            // /api/v1/admin or /api/v2/admin at any release (only Pleroma's /api/v1/pleroma/admin).
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.InstanceV2] = FeatureGate.Never,
            [ServerFeature.FiltersV2] = FeatureGate.Never,
            [ServerFeature.FilterBlur] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.DeleteMedia] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,
            [ServerFeature.ProfileApi] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.ExcludeDirect] = FeatureGate.Never,
            [ServerFeature.AnnualReports] = FeatureGate.Never,
            [ServerFeature.AnnualReportGeneration] = FeatureGate.Never,
            [ServerFeature.Collections] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,
            [ServerFeature.AdminAccounts] = FeatureGate.Never,
            [ServerFeature.AdminAccountsV2] = FeatureGate.Never,
            [ServerFeature.AdminReports] = FeatureGate.Never,
            [ServerFeature.AdminReportsUnresolvedFilter] = FeatureGate.Never,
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

            // Left unknown: MultipleAccountsAndStatuses (statuses only); QuotesWrite
            // (quoted_status_id since 3.18.0, but no quotes list, policy or revocation);
            // OAuthSignUp (the OAuth controller was not read).
        };
}
