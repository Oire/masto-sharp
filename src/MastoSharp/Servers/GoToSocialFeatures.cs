namespace Oire.MastoSharp.Servers;

/// <summary>GoToSocial's features, by the version its NodeInfo reports (<c>0.22.3</c>).</summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>superseriousbusiness/gotosocial</c> on Codeberg: the
/// release notes of every release (0.1.0 to 0.22.3, through Codeberg's API), and the routes and
/// models under <c>internal/api/</c> on <c>main</c> (commit <c>ebb44901</c>) and at each release tag.
/// The API pages of docs.gotosocial.org answered 404. An endpoint GoToSocial answers with an empty
/// list and nothing more counts as not having the feature; a feature GoToSocial has only in part,
/// or only on <c>main</c> after its latest release, is left unknown.
/// </remarks>
internal static class GoToSocialFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // Release notes 0.3.1: "Implement media v2 endpoint (#480)".
            [ServerFeature.MediaV2] = FeatureGate.Since(0, 3, 1),

            // Release notes 0.7.0: bookmarks (#1168), /api/v2/instance (#1409).
            [ServerFeature.Bookmarks] = FeatureGate.Since(0, 7, 0),
            [ServerFeature.InstanceV2] = FeatureGate.Since(0, 7, 0),

            // Release notes 0.8.0: several subscriptions on one WebSocket (#1489).
            [ServerFeature.StreamingMultiplex] = FeatureGate.Since(0, 8, 0),

            // Release notes 0.9.0: notifications of a followed account's posts (#1680).
            [ServerFeature.FollowNotify] = FeatureGate.Since(0, 9, 0),

            // The lookup route (#1836) is first in the tag v0.10.0.
            [ServerFeature.AccountLookup] = FeatureGate.Since(0, 10, 0),

            // Release notes 0.11.0: markers (#1989), private notes on accounts (#1982).
            [ServerFeature.Markers] = FeatureGate.Since(0, 11, 0),
            [ServerFeature.AccountNotes] = FeatureGate.Since(0, 11, 0),

            // Release notes 0.12.0: explicit domain allows (#2200).
            [ServerFeature.AdminDomainAllows] = FeatureGate.Since(0, 12, 0),

            // Release notes 0.13.0: "Create, view, and vote in polls" (#2330).
            [ServerFeature.Polls] = FeatureGate.Since(0, 13, 0),

            // Release notes 0.15.0: filters v1 (#2594); still served beside v2.
            [ServerFeature.FiltersV1] = FeatureGate.Since(0, 15, 0),

            // Release notes 0.16.0: filters v2 (#2936), timed mutes; /api/v2/admin/accounts.
            [ServerFeature.FiltersV2] = FeatureGate.Since(0, 16, 0),
            [ServerFeature.MuteDuration] = FeatureGate.Since(0, 16, 0),
            [ServerFeature.AdminAccountsV2] = FeatureGate.Since(0, 16, 0),

            // Release notes 0.17.0: conversations (#3013; a stub returning [] in 0.16.0), followed
            // hashtags (#3141), exclusive lists (#3280), the avatar's and header's descriptions,
            // local_only (#3222; before it, the inverse federated on posting), and interaction
            // policies (#3108, #3215, #3314).
            [ServerFeature.Conversations] = FeatureGate.Since(0, 17, 0),
            [ServerFeature.FollowedTags] = FeatureGate.Since(0, 17, 0),
            [ServerFeature.ExclusiveLists] = FeatureGate.Since(0, 17, 0),
            [ServerFeature.ImageDescriptions] = FeatureGate.Since(0, 17, 0),
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Since(0, 17, 0),
            [ServerFeature.InteractionPolicies] = FeatureGate.Since(0, 17, 0),

            // Release notes 0.18.0: editing statuses and their history (#3628), push notifications
            // (#3587), always encrypted as RFC 8291 says (model/webpushsubscription.go: "For
            // GotoSocial, this is always true").
            [ServerFeature.Edit] = FeatureGate.Since(0, 18, 0),
            [ServerFeature.WebPush] = FeatureGate.Since(0, 18, 0),
            [ServerFeature.StandardWebPush] = FeatureGate.Since(0, 18, 0),

            // Release notes 0.20.0: scheduled statuses (#4274), the blur filter action (#4371).
            [ServerFeature.ScheduledStatuses] = FeatureGate.Since(0, 20, 0),
            [ServerFeature.FilterBlur] = FeatureGate.Since(0, 20, 0),

            // Release notes 0.22.0: the accounts directory (#4707; local accounts only, and it needs
            // a token unless the directory is open); client/admin/reportsget.go reads unresolved.
            [ServerFeature.Directory] = FeatureGate.Since(0, 22, 0),
            [ServerFeature.AdminReportsUnresolvedFilter] = FeatureGate.Since(0, 22, 0),

            // Answered with an empty list and nothing more: featured hashtags (since 0.7.0),
            // announcements (since 0.18.0), trends and suggestions v2 (since 0.20.0, #4435).
            [ServerFeature.FeaturedTags] = FeatureGate.Never,
            [ServerFeature.Announcements] = FeatureGate.Never,
            [ServerFeature.AnnouncementReactionsSwitch] = FeatureGate.Never,
            [ServerFeature.TrendingStatusesAndLinks] = FeatureGate.Never,
            [ServerFeature.SuggestionsV2] = FeatureGate.Never,

            // /api/v1/profile has only the avatar's and header's deletion (0.16.0).
            [ServerFeature.ProfileApi] = FeatureGate.Never,

            // Release notes 0.21.0: quotes are not implemented; the status model has no quote.
            [ServerFeature.QuotesRead] = FeatureGate.Never,
            [ServerFeature.QuotesWrite] = FeatureGate.Never,

            // Not in the routes or the models on main: the notifications module has only the v1
            // list, one notification and clear; no /.well-known/oauth-authorization-server.
            [ServerFeature.FamiliarFollowers] = FeatureGate.Never,
            [ServerFeature.Translation] = FeatureGate.Never,
            [ServerFeature.FollowLanguages] = FeatureGate.Never,
            [ServerFeature.GroupedNotifications] = FeatureGate.Never,
            [ServerFeature.NotificationPolicy] = FeatureGate.Never,
            [ServerFeature.UnreadCount] = FeatureGate.Never,
            [ServerFeature.LinkTimeline] = FeatureGate.Never,
            [ServerFeature.AuthorizationServerMetadata] = FeatureGate.Never,
            [ServerFeature.Endorsements] = FeatureGate.Never,
            [ServerFeature.FeatureTagsByName] = FeatureGate.Never,
            [ServerFeature.DeleteMedia] = FeatureGate.Never,
            [ServerFeature.OAuthUserInfo] = FeatureGate.Never,
            [ServerFeature.ContextAsyncRefresh] = FeatureGate.Never,
            [ServerFeature.NotificationSupportedTypes] = FeatureGate.Never,
            [ServerFeature.ExcludeDirect] = FeatureGate.Never,
            [ServerFeature.AnnualReports] = FeatureGate.Never,
            [ServerFeature.AnnualReportGeneration] = FeatureGate.Never,
            [ServerFeature.Collections] = FeatureGate.Never,
            [ServerFeature.HomeTimelineFilters] = FeatureGate.Never,
            [ServerFeature.OAuthSignUp] = FeatureGate.Never,
            [ServerFeature.AccountState] = FeatureGate.Never,
            [ServerFeature.AdminServerChecks] = FeatureGate.Never,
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

            // The status model has expires_in only in a poll; posts do not expire.
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,

            // Left unknown: RemoveFromFollowers and the accounts half of
            // MultipleAccountsAndStatuses are only on main after 0.22.3 (the statuses half came in
            // 0.22.0); AdminAccounts (0.16.0) takes only the suspend action; AdminReports (0.7.0)
            // has no assigning or reopening; AdminDomainBlocks blocks are suspensions only, with no
            // severity, reject_media or reject_reports.
        };
}
