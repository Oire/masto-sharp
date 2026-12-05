namespace Oire.MastoSharp.Servers;

/// <summary>Sharkey's features, by the version its NodeInfo reports (<c>2025.4.8</c>).</summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>TransFem-org/Sharkey</c> on activitypub.software, through
/// its GitLab API (which answered, though its web pages refuse automated reads): its Mastodon layer
/// under <c>packages/backend/src/server/api/mastodon/</c>, the bundled Misskey client
/// <c>packages/megalodon/</c> that layer calls, the streaming, OAuth and well-known services, on
/// <c>stable</c> (2025.4.8), <c>develop</c> and the tags from <c>2023.9.1.beta4</c> to
/// <c>2025.4.3</c>; and the release notes from 2024.3.1 to 2025.4.8 (its <c>CHANGELOG.md</c> is
/// Misskey's). The Mastodon routes barely changed across releases, so a feature is known from the
/// release it was read in. A route whose Misskey call is not implemented (an error 500), or that
/// answers only an empty list, counts as not having the feature; a feature Sharkey has only in
/// part, or only on <c>develop</c>, is left unknown. Firefish is not answered from this table: its
/// source could not be read.
/// </remarks>
internal static class SharkeyFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // In the Mastodon layer at 2023.9.1.beta4, the earliest Sharkey tag found: reactions
            // on the react and unreact paths with the top-level reactions.
            [ServerFeature.Polls] = FeatureGate.KnownIn(2023, 9, 1),
            [ServerFeature.MediaV2] = FeatureGate.KnownIn(2023, 9, 1),
            [ServerFeature.AccountLookup] = FeatureGate.KnownIn(2023, 9, 1),
            [ServerFeature.SuggestionsV2] = FeatureGate.KnownIn(2023, 9, 1),
            [ServerFeature.Edit] = FeatureGate.KnownIn(2023, 9, 1),
            [ServerFeature.EmojiReactions] = FeatureGate.KnownIn(2023, 9, 1),

            // A status's quote is the quoted status with quote_id, which Status.Quote reads (read
            // on stable); quotes are posted only with quote_id.
            [ServerFeature.QuotesRead] = FeatureGate.KnownIn(2025, 4, 8),
            [ServerFeature.QuotesWrite] = FeatureGate.Never,

            // Routed, but the Misskey client rejects every filter call as not implemented, and an
            // account's featured hashtags and the followed hashtags are always an empty list.
            [ServerFeature.FiltersV1] = FeatureGate.Never,
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.FollowedTags] = FeatureGate.Never,

            // No Mastodon streaming API: the WebSocket speaks Misskey's protocol.
            [ServerFeature.StreamingMultiplex] = FeatureGate.Never,

            // Not in the Mastodon layer on stable, or not passed on to Misskey (a mute's
            // duration, notify on follow, local_only on posting).
            [ServerFeature.Markers] = FeatureGate.Never,
            [ServerFeature.Directory] = FeatureGate.Never,
            [ServerFeature.AccountNotes] = FeatureGate.Never,
            [ServerFeature.MuteDuration] = FeatureGate.Never,
            [ServerFeature.FollowNotify] = FeatureGate.Never,
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Never,
            [ServerFeature.FiltersV2] = FeatureGate.Never,
            [ServerFeature.Translation] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.ExclusiveLists] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.MultipleAccountsAndStatuses] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.FilterBlur] = FeatureGate.Never,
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
            [ServerFeature.OAuthSignUp] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
            [ServerFeature.WebPush] = FeatureGate.Never,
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
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Never,
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Left unknown: in part, Conversations (reading only), Bookmarks (listing only: the
            // Misskey client rejects bookmarking), TrendingStatusesAndLinks (trending links are
            // always an empty list), Announcements (dismissing reads the ID from the body, not the
            // path), AuthorizationServerMetadata (Misskey's, listing Misskey's permissions as
            // scopes); ScheduledStatuses, which the 2024.11.1 release notes announce for the
            // Mastodon API while the code read passes scheduled_at on to nothing; InstanceV2, only
            // on develop.
        };
}
