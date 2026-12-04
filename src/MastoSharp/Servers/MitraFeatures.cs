namespace Oire.MastoSharp.Servers;

/// <summary>
/// Mitra's features, by the version its NodeInfo reports (<c>6.1.0</c>; its instance document's
/// <c>4.0.0 (compatible; Mitra 6.1.0)</c> names the same version).
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>silverpill/mitra</c> on Codeberg, branch <c>main</c> (the
/// same as its latest release, 6.1.0): the routes in <c>mitra_api/src/mastodon_api/mod.rs</c> and
/// each module's <c>views.rs</c> and <c>types.rs</c>, <c>mitra_api/src/server.rs</c>,
/// <c>docs/openapi.yaml</c>, and <c>CHANGELOG.md</c> (which begins at 1.9.0). A feature Mitra has
/// only in part is left unknown, with what it lacks.
/// </remarks>
internal static class MitraFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // CHANGELOG 1.9.0, its first entry, lists GET /api/v1/accounts/lookup.
            [ServerFeature.AccountLookup] = FeatureGate.Since(1, 9, 0),

            // CHANGELOG 2.7.0: "Added /api/v2/media".
            [ServerFeature.MediaV2] = FeatureGate.Since(2, 7, 0),

            // CHANGELOG 2.17.0: removing a follower.
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Since(2, 17, 0),

            // CHANGELOG 2.18.0: /api/v2/instance (with no api_versions).
            [ServerFeature.InstanceV2] = FeatureGate.Since(2, 18, 0),

            // CHANGELOG 2.21.0: PUT and DELETE /api/v1/pleroma/statuses/:id/reactions/:emoji; the
            // reactions on a status since 2.20.0, the list of who reacted since 4.5.0.
            [ServerFeature.EmojiReactions] = FeatureGate.Since(2, 21, 0),

            // CHANGELOG 2.25.0: pleroma.quote and pleroma.quote_visible, which Status.Quote reads;
            // 4.6.0 added Mastodon's quote. Quotes are posted with quote_id, not quoted_status_id,
            // and there is no quote policy, list or revocation.
            [ServerFeature.QuotesRead] = FeatureGate.Since(2, 25, 0),
            [ServerFeature.QuotesWrite] = FeatureGate.Never,

            // CHANGELOG 3.3.0: "Added API endpoints for bookmark management".
            [ServerFeature.Bookmarks] = FeatureGate.Since(3, 3, 0),

            // CHANGELOG 3.13.0: reading and voting; 3.15.0: "Implemented poll publishing".
            [ServerFeature.Polls] = FeatureGate.Since(3, 15, 0),

            // CHANGELOG 3.14.0 already changes /api/v1/markers; the release that added it is not named.
            [ServerFeature.Markers] = FeatureGate.KnownIn(3, 14, 0),

            // CHANGELOG 4.6.0 changes the directory's order; the release that added it is not named.
            [ServerFeature.Directory] = FeatureGate.KnownIn(4, 6, 0),

            // CHANGELOG 4.20.0: "Implemented /api/v1/conversations" (reading).
            [ServerFeature.Conversations] = FeatureGate.Since(4, 20, 0),

            // CHANGELOG 3.22.0: /api/v2/filters "returning empty array", and nothing to create a
            // filter with, which counts as not having it.
            [ServerFeature.FiltersV2] = FeatureGate.Never,

            // Only DELETE /api/v1/admin/accounts/:id (4.9.0): no list, no account, no action.
            [ServerFeature.AdminAccounts] = FeatureGate.Never,

            // Not in the routes or the forms at 6.1.0.
            [ServerFeature.ScheduledStatuses] = FeatureGate.Never,
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.AccountNotes] = FeatureGate.Never,
            [ServerFeature.MuteDuration] = FeatureGate.Never,
            [ServerFeature.FollowNotify] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.SuggestionsV2] = FeatureGate.Never,
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Never,
            [ServerFeature.Translation] = FeatureGate.Never,
            [ServerFeature.FollowedTags] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.FilterBlur] = FeatureGate.Never,
            [ServerFeature.DeleteMedia] = FeatureGate.Never,
            [ServerFeature.ProfileApi] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.ExcludeDirect] = FeatureGate.Never,
            [ServerFeature.AnnualReports] = FeatureGate.Never,
            [ServerFeature.AnnualReportGeneration] = FeatureGate.Never,
            [ServerFeature.Collections] = FeatureGate.Never,
            [ServerFeature.ImageDescriptions] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.Announcements] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.WebPush] = FeatureGate.Never,
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
            [ServerFeature.FiltersV1] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,

            // server.rs serves only WebFinger and NodeInfo under /.well-known; the oauth scope has
            // only authorize (no prompt or invite_code), token and revoke.
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.OAuthSignUp] = FeatureGate.Never,

            // Mitra has no streaming API at all.
            [ServerFeature.StreamingMultiplex] = FeatureGate.Never,

            // The admin API is only the account deletion above and /api/v2/admin/accounts (5.9.0,
            // without the origin, status and permissions filters, so left unknown).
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
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,

            // The visibilities are public, unlisted, private, direct, subscribers, group and
            // conversation: no local one, and no local_only. No expires_in on posting, no chats,
            // no bubble timeline, no interaction policies.
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Never,
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Left unknown, as Mitra has them only in part: Edit (no edit history route),
            // NotificationPolicy (a read-only policy, no requests), MultipleAccountsAndStatuses
            // (statuses only, 5.8.0), ExclusiveLists (every list is exclusive, which cannot be
            // set), AdminAccountsV2 (no filters).
        };
}
