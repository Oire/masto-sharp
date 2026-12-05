namespace Oire.MastoSharp.Servers;

/// <summary>Pixelfed's features, by the version its NodeInfo reports (<c>0.15.2</c>).</summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>pixelfed/pixelfed</c> on GitHub: <c>routes/api.php</c> (the
/// OAuth API), <c>routes/web-api.php</c> and <c>routes/web.php</c> at every release tag from
/// <c>v0.10.0</c> to <c>v0.15.2</c> and on <c>dev</c>; <c>ApiV1Controller</c> at each tag (to tell a
/// real endpoint from one that always answers an empty list), <c>ApiV2Controller</c>,
/// <c>StatusEditController</c>, <c>PollController</c>, <c>CustomFilterController</c> and the status
/// transformers; and <c>CHANGELOG.md</c> (which stops at 0.14.3). docs.pixelfed.org's API page
/// answered 404. An endpoint answering an empty list and nothing more counts as not having the
/// feature; a feature Pixelfed has only in part is left unknown.
/// </remarks>
internal static class PixelfedFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // routes/api.php: bookmarks first at v0.10.10.
            [ServerFeature.Bookmarks] = FeatureGate.Since(0, 10, 10),

            // routes/api.php at v0.11.3: markers, POST /api/v2/media.
            [ServerFeature.Markers] = FeatureGate.Since(0, 11, 3),
            [ServerFeature.MediaV2] = FeatureGate.Since(0, 11, 3),

            // CHANGELOG 0.11.7: /api/v2/instance, /api/v1/followed_tags.
            [ServerFeature.InstanceV2] = FeatureGate.Since(0, 11, 7),
            [ServerFeature.FollowedTags] = FeatureGate.Since(0, 11, 7),

            // CHANGELOG 0.11.8: "Post edits (#4416)", with the history.
            [ServerFeature.Edit] = FeatureGate.Since(0, 11, 8),

            // CHANGELOG 0.12.4: "Implement Admin Domain Blocks API (Mastodon API Compatible)".
            [ServerFeature.AdminDomainBlocks] = FeatureGate.Since(0, 12, 4),

            // routes/api.php at v0.12.6: removing a follower; CustomFilterController at v0.12.6
            // takes the blur action (CHANGELOG: "Custom Filters (#5928)").
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Since(0, 12, 6),
            [ServerFeature.FilterBlur] = FeatureGate.Since(0, 12, 6),

            // routes/api.php at v0.12.7: accounts/lookup.
            [ServerFeature.AccountLookup] = FeatureGate.Since(0, 12, 7),

            // Reading conversations is real from 0.11.2 (an empty list before); deleting one and
            // marking it read came in 0.14.2.
            [ServerFeature.Conversations] = FeatureGate.KnownIn(0, 14, 2),

            // Always an empty list in ApiV1Controller: filters v1, endorsements, trends,
            // announcements, suggestions.
            [ServerFeature.FiltersV1] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Never,
            [ServerFeature.Announcements] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.SuggestionsV2] = FeatureGate.Never,

            // Not in the routes or the controllers on dev. Pixelfed's own directory, collections,
            // push, direct messages and admin API are under other paths (/api/v1.1/…, /api/admin/…),
            // and it has no /api/v1/streaming; statuses carry no quote.
            [ServerFeature.ScheduledStatuses] = FeatureGate.Never,
            [ServerFeature.Directory] = FeatureGate.Never,
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.AccountNotes] = FeatureGate.Never,
            [ServerFeature.MuteDuration] = FeatureGate.Never,
            [ServerFeature.FollowNotify] = FeatureGate.Never,
            [ServerFeature.StreamingMultiplex] = FeatureGate.Never,
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.Translation] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.ExclusiveLists] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.MultipleAccountsAndStatuses] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Never,
            [ServerFeature.QuotesRead] = FeatureGate.Never,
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
            [ServerFeature.ImageDescriptions] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
            [ServerFeature.WebPush] = FeatureGate.Never,
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
            [ServerFeature.AdminAccounts] = FeatureGate.Never,
            [ServerFeature.AdminAccountsV2] = FeatureGate.Never,
            [ServerFeature.AdminReports] = FeatureGate.Never,
            [ServerFeature.AdminReportsUnresolvedFilter] = FeatureGate.Never,
            [ServerFeature.AdminDomainAllows] = FeatureGate.Never,
            [ServerFeature.AdminEmailDomainBlocks] = FeatureGate.Never,
            [ServerFeature.AdminIpBlocks] = FeatureGate.Never,
            [ServerFeature.AdminCanonicalEmailBlocks] = FeatureGate.Never,
            [ServerFeature.AdminTrends] = FeatureGate.Never,
            [ServerFeature.AdminTrendsReview] = FeatureGate.Never,
            [ServerFeature.AdminTags] = FeatureGate.Never,
            [ServerFeature.AdminMetrics] = FeatureGate.Never,
            [ServerFeature.AdminRetention] = FeatureGate.Never,
            [ServerFeature.EmojiReactions] = FeatureGate.Never,
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Never,
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Left unknown: Polls (read and voted on through the web session's routes, not the
            // OAuth API, and not posted); FiltersV2 (0.12.6, without the keyword and status
            // sub-resources); QuotesWrite (only quote_approval_policy and the interaction policy
            // route, 0.14.0: no quoted_status_id, list or revocation); OAuthSignUp (the
            // authorization controller was not read).
        };
}
