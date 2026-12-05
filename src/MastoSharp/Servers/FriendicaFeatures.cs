namespace Oire.MastoSharp.Servers;

/// <summary>
/// Friendica's features, by the version its NodeInfo reports, a year and a month (<c>2026.05</c>,
/// read as 2026.5.0).
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>friendica/friendica</c> on GitHub: <c>static/routes.config.php</c>
/// at every release tag from 2019.12 to 2026.05 (its latest release, 2026.05-1), on the
/// <c>2026.08-rc</c> branch and on <c>develop</c>; the modules under <c>src/Module/Api/Mastodon/</c>
/// and the entities under <c>src/Object/Api/Mastodon/</c>; <c>CHANGELOG</c>; and its Mastodon API page,
/// now <c>doc/en/spec/api/mastodon.md</c> (the <c>doc/API-Mastodon.md</c> the plan names has moved).
/// A route Friendica maps to its <c>Unimplemented</c> module, or answers with empty data, counts
/// as not having the feature. A feature Friendica has only in part, or only on <c>2026.08-rc</c> or
/// <c>develop</c>, is left unknown.
/// </remarks>
internal static class FriendicaFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // The routes at 2020.09 (CHANGELOG: "Added the directory API endpoint").
            [ServerFeature.Directory] = FeatureGate.Since(2020, 9),

            // The routes at 2021.07 (Unimplemented at 2021.04).
            [ServerFeature.Conversations] = FeatureGate.Since(2021, 7),
            [ServerFeature.Markers] = FeatureGate.Since(2021, 7),
            [ServerFeature.Bookmarks] = FeatureGate.Since(2021, 7),
            [ServerFeature.AccountNotes] = FeatureGate.Since(2021, 7),

            // The routes at 2021.09: the push subscription.
            [ServerFeature.WebPush] = FeatureGate.Since(2021, 9),

            // The routes at 2022.06: POST /api/v{version}/media.
            [ServerFeature.MediaV2] = FeatureGate.Since(2022, 6),

            // 2022.12: notify on follow (Accounts/Follow.php), suggestions with their source
            // (Suggestions.php), trends, followed hashtags (the routes).
            [ServerFeature.FollowNotify] = FeatureGate.Since(2022, 12),
            [ServerFeature.SuggestionsV2] = FeatureGate.Since(2022, 12),
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Since(2022, 12),
            [ServerFeature.FollowedTags] = FeatureGate.Since(2022, 12),

            // 2023.04: /api/v2/instance (the routes); a status's quote, the quoted status itself,
            // which Status.Quote reads (src/Object/Api/Mastodon/Status.php).
            [ServerFeature.InstanceV2] = FeatureGate.Since(2023, 4),
            [ServerFeature.QuotesRead] = FeatureGate.Since(2023, 4),

            // The routes at 2024.03: accounts/lookup.
            [ServerFeature.AccountLookup] = FeatureGate.Since(2024, 3),

            // Unimplemented or empty at 2026.05 and on develop. Friendica has no streaming at all,
            // and quotes are posted with quote_id.
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.MuteDuration] = FeatureGate.Never,
            [ServerFeature.StreamingMultiplex] = FeatureGate.Never,
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Never,
            [ServerFeature.FiltersV2] = FeatureGate.Never,
            [ServerFeature.FiltersV1] = FeatureGate.Never,
            [ServerFeature.FilterBlur] = FeatureGate.Never,
            [ServerFeature.Translation] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.ExclusiveLists] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.QuotesWrite] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,
            [ServerFeature.ProfileApi] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.ExcludeDirect] = FeatureGate.Never,
            [ServerFeature.AnnualReports] = FeatureGate.Never,
            [ServerFeature.AnnualReportGeneration] = FeatureGate.Never,
            [ServerFeature.Collections] = FeatureGate.Never,
            [ServerFeature.ImageDescriptions] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.OAuthSignUp] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.Announcements] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
            [ServerFeature.AdminAccountsV2] = FeatureGate.Never,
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

            // No chats, bubble timeline, local-only visibility (Friendica's own extension is a
            // circle's number in visibility), expires_in on posting, or interaction policies.
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Never,
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Left unknown: in part, ScheduledStatuses (2021.07, no rescheduling), Polls (2022.06,
            // read only: voting is Unimplemented and posting ignores poll), Edit (2022.06, no
            // history); only on 2026.08-rc or develop after 2026.05, MultipleAccountsAndStatuses,
            // AuthorizationServerMetadata, DeleteMedia, AdminAccounts, AdminReports,
            // AdminReportsUnresolvedFilter and EmojiReactions (on develop only: Pleroma's paths and
            // the react and unreact of Iceshrimp.NET and Sharkey, which ReactionsApi does not send to
            // Friendica until a release has them).
        };
}
