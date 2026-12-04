namespace Oire.MastoSharp.Servers;

/// <summary>
/// Iceshrimp.NET's features, by the version its NodeInfo reports (<c>2026.1.4-beta</c>). Its
/// betas of one year share their numbers (2024.1-beta1 to beta4 are all 2024.1.0), so a feature
/// one of them added is known only from the next year's release.
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>iceshrimp/Iceshrimp.NET</c> on iceshrimp.dev: the
/// <c>[Route]</c> and <c>[Http…]</c> attributes, request schemas and entities of every controller
/// under <c>Iceshrimp.Backend/Controllers/Mastodon/</c> and <c>…/Pleroma/</c>, the streaming
/// <c>WebSocketConnection</c>, <c>Pages/OAuth/Authorize.razor</c> and <c>CHANGELOG.md</c>, on
/// <c>dev</c> and at the tags <c>v2024.1-beta1</c> to <c>beta4</c>, <c>v2025.1-beta5</c>,
/// <c>v2026.1-beta</c> and <c>v2026.1.4-beta</c> (the latest release). A feature Iceshrimp.NET has
/// only in part, or only on <c>dev</c> after its latest release, is left unknown.
/// </remarks>
internal static class IceshrimpNetFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // In the routes and schemas of v2024.1-beta1, the first release: reactions on the
            // react and unreact paths with the top-level reactions; a quote as the quoted status
            // with quote_id, which Status.Quote reads (Mastodon's form since 2026.1-beta).
            [ServerFeature.Conversations] = FeatureGate.Since(2024, 1),
            [ServerFeature.Polls] = FeatureGate.Since(2024, 1),
            [ServerFeature.Markers] = FeatureGate.Since(2024, 1),
            [ServerFeature.Bookmarks] = FeatureGate.Since(2024, 1),
            [ServerFeature.MediaV2] = FeatureGate.Since(2024, 1),
            [ServerFeature.MuteDuration] = FeatureGate.Since(2024, 1),
            [ServerFeature.StreamingMultiplex] = FeatureGate.Since(2024, 1),
            [ServerFeature.AccountLookup] = FeatureGate.Since(2024, 1),
            [ServerFeature.Edit] = FeatureGate.Since(2024, 1),
            [ServerFeature.InstanceV2] = FeatureGate.Since(2024, 1),
            [ServerFeature.FiltersV2] = FeatureGate.Since(2024, 1),
            [ServerFeature.ExclusiveLists] = FeatureGate.Since(2024, 1),
            [ServerFeature.WebPush] = FeatureGate.Since(2024, 1),
            [ServerFeature.EmojiReactions] = FeatureGate.Since(2024, 1),
            [ServerFeature.QuotesRead] = FeatureGate.Since(2024, 1),

            // The routes: remove_from_followers first at v2024.1-beta4, which reads as 2024.1.0
            // like the betas without it.
            [ServerFeature.RemoveFromFollowers] = FeatureGate.KnownIn(2025, 1),

            // CHANGELOG v2025.1-beta5: several accounts and statuses in one request.
            [ServerFeature.MultipleAccountsAndStatuses] = FeatureGate.Since(2025, 1),

            // CHANGELOG v2026.1-beta: scheduling, private notes, the OAuth server metadata, the
            // avatar's and banner's descriptions, the bubble timeline.
            [ServerFeature.ScheduledStatuses] = FeatureGate.Since(2026, 1),
            [ServerFeature.AccountNotes] = FeatureGate.Since(2026, 1),
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Since(2026, 1),
            [ServerFeature.ImageDescriptions] = FeatureGate.Since(2026, 1),
            [ServerFeature.BubbleTimeline] = FeatureGate.Since(2026, 1),

            // Not in the routes or the schemas on dev: following takes only reblogs (with a TODO
            // for notify and languages), filters have warn and hide, the Mastodon layer has no
            // admin controller, an account's featured hashtags are always an empty list, and only
            // filters v2 are served.
            [ServerFeature.Directory] = FeatureGate.Never,
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.FollowNotify] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.SuggestionsV2] = FeatureGate.Never,
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Never,
            [ServerFeature.FollowedTags] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.FilterBlur] = FeatureGate.Never,
            [ServerFeature.FiltersV1] = FeatureGate.Never,
            [ServerFeature.DeleteMedia] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.AnnualReports] = FeatureGate.Never,
            [ServerFeature.AnnualReportGeneration] = FeatureGate.Never,
            [ServerFeature.Collections] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.OAuthSignUp] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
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
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Left unknown: Announcements (reacting answers 501); LocalOnlyPosts (local_only is
            // taken on posting, but a status shows it only to a token marked as a Pleroma or Akkoma
            // client); QuotesWrite (quoted_status_id since 2026.1-beta, but no quote policy, list
            // or revocation on Mastodon's paths); and what only dev has after 2026.1.4-beta:
            // Translation, ProfileApi, ExcludeDirect.
        };
}
