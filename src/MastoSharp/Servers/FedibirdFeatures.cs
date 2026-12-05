namespace Oire.MastoSharp.Servers;

/// <summary>
/// Fedibird's features. Fedibird reports <c>0.1</c> as its NodeInfo version on every build, and no
/// <c>api_versions</c>, so neither can gate a feature: each entry here holds for any Fedibird
/// that a source of its current code settles.
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>fedibird/mastodon</c> on GitHub, branch <c>fedibird</c>
/// (its default branch, based on Mastodon 4.2.13; <c>main</c> is a stale 3.4.1 base, last changed
/// in 2022, and there are no releases): <c>config/routes.rb</c>, the API controllers, the
/// serializers (the instance, status, list and announcement ones), <c>CustomFilter</c>,
/// <c>PostStatusService</c> and <c>streaming/index.js</c>.
/// </remarks>
internal static class FedibirdFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // In config/routes.rb and the controllers, as Mastodon 4.2 has them.
            [ServerFeature.Conversations] = FeatureGate.Always,
            [ServerFeature.ScheduledStatuses] = FeatureGate.Always,
            [ServerFeature.Polls] = FeatureGate.Always,
            [ServerFeature.Markers] = FeatureGate.Always,
            [ServerFeature.Directory] = FeatureGate.Always,
            [ServerFeature.FeaturedTags] = FeatureGate.Always,
            [ServerFeature.Bookmarks] = FeatureGate.Always,
            [ServerFeature.MediaV2] = FeatureGate.Always,
            [ServerFeature.AccountNotes] = FeatureGate.Always,
            [ServerFeature.MuteDuration] = FeatureGate.Always,
            [ServerFeature.FollowNotify] = FeatureGate.Always,
            [ServerFeature.FollowLanguages] = FeatureGate.Always,
            [ServerFeature.StreamingMultiplex] = FeatureGate.Always,
            [ServerFeature.AccountLookup] = FeatureGate.Always,
            [ServerFeature.SuggestionsV2] = FeatureGate.Always,
            [ServerFeature.Edit] = FeatureGate.Always,
            [ServerFeature.FamiliarFollowers] = FeatureGate.Always,
            [ServerFeature.RemoveFromFollowers] = FeatureGate.Always,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Always,
            [ServerFeature.InstanceV2] = FeatureGate.Always,
            [ServerFeature.FiltersV2] = FeatureGate.Always,
            [ServerFeature.FiltersV1] = FeatureGate.Always,
            [ServerFeature.Translation] = FeatureGate.Always,
            [ServerFeature.FollowedTags] = FeatureGate.Always,
            [ServerFeature.UnreadCount] = FeatureGate.Always,
            [ServerFeature.MultipleAccountsAndStatuses] = FeatureGate.Always,
            [ServerFeature.Announcements] = FeatureGate.Always,
            [ServerFeature.WebPush] = FeatureGate.Always,
            [ServerFeature.AdminAccounts] = FeatureGate.Always,
            [ServerFeature.AdminAccountsV2] = FeatureGate.Always,
            [ServerFeature.AdminReports] = FeatureGate.Always,
            [ServerFeature.AdminDomainBlocks] = FeatureGate.Always,
            [ServerFeature.AdminDomainAllows] = FeatureGate.Always,
            [ServerFeature.AdminEmailDomainBlocks] = FeatureGate.Always,
            [ServerFeature.AdminIpBlocks] = FeatureGate.Always,
            [ServerFeature.AdminCanonicalEmailBlocks] = FeatureGate.Always,
            [ServerFeature.AdminTrends] = FeatureGate.Always,
            [ServerFeature.AdminTrendsReview] = FeatureGate.Always,
            [ServerFeature.AdminTags] = FeatureGate.Always,
            [ServerFeature.AdminMetrics] = FeatureGate.Always,
            [ServerFeature.AdminRetention] = FeatureGate.Always,

            // Its own top-level quote (the quoted status) with quote_id, which Status.Quote reads;
            // posting takes quote_id, and there is no quote policy, list or revocation.
            [ServerFeature.QuotesRead] = FeatureGate.Always,
            [ServerFeature.QuotesWrite] = FeatureGate.Never,

            // REST::ListSerializer always sends exclusive: false ("intentionally unsupported").
            [ServerFeature.ExclusiveLists] = FeatureGate.Never,

            // Endorsements only in their pre-4.4 form (GET /api/v1/endorsements, accounts/:id/pin).
            [ServerFeature.Endorsements] = FeatureGate.Never,

            // CustomFilter's actions are warn and hide.
            [ServerFeature.FilterBlur] = FeatureGate.Never,

            // /api/v1/profile has only Mastodon 4.2's avatar and header deletion.
            [ServerFeature.ProfileApi] = FeatureGate.Never,

            // Not in the routes, the controllers' parameters or the serializers: Mastodon 4.3 and
            // later.
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.DeleteMedia] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,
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
            [ServerFeature.StandardWebPush] = FeatureGate.Never,
            [ServerFeature.AdminReportsUnresolvedFilter] = FeatureGate.Never,

            // PUT /api/v1/statuses/:id/emoji_reactions/:emoji, POST …/emoji_unreaction and GET
            // …/emoji_reactioned_by, with the top-level emoji_reactions.
            [ServerFeature.EmojiReactions] = FeatureGate.Always,

            // Its visibilities (public, unlisted, private, direct, limited, mutual, personal,
            // external) have no local one, and there is no local_only on posting; no chats, no
            // bubble timeline, no interaction policies.
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Never,
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Api::V1::StatusesController takes expires_in in seconds (and expires_at and
            // expires_action, which the library does not send), PostStatusService refuses 40
            // seconds or less, and REST::StatusSerializer sends expires_at at the top level, which
            // Status.ExpiresAt reads.
            [ServerFeature.ExpiringPosts] = FeatureGate.Always,
        };
}
