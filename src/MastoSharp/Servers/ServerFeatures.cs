using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Servers;

/// <summary>
/// Answers whether a server supports each <see cref="ServerFeature"/>, so a caller can offer only
/// what the server has.
/// </summary>
/// <remarks>
/// <para>
/// For Mastodon (glitch-soc and Hometown included), each feature has the version that added it,
/// compared through <see cref="ServerVersion.IsAtLeast"/> (so a prerelease counts as its release),
/// and, for the features added since Mastodon 4.5, the API version
/// (<see cref="ServerInfo.MastodonApiVersion"/>), which wins when the server reports one. The
/// features Mastodon lacks (emoji reactions, chats and the rest) are unsupported on Mastodon, and
/// answered for glitch-soc and Hometown, known by their build label (<c>5.0.0+glitch</c>,
/// <c>4.4.10+hometown-1.1.2</c>), from their own sources; on another build label they are
/// <see cref="FeatureSupport.Unknown"/>.
/// </para>
/// <para>
/// The other servers are answered from a table written from each one's documentation, changelog
/// or source code, comparing its own version: a feature is supported from the release that added
/// it, unsupported before that release or where the server lacks it, and
/// <see cref="FeatureSupport.Unknown"/> where no source settles it, where the server has it only in
/// part, or where the server reports no version. Fedibird, whose version is always <c>0.1</c>, is
/// answered from its current code, and by its Mastodon API version should it report one. A
/// software the library does not know is always <see cref="FeatureSupport.Unknown"/>. The sources
/// are listed in <c>docs/coverage.md</c>.
/// </para>
/// <para>
/// <see cref="ServerFeature.PostFormats"/> is answered on every server from
/// <see cref="ServerInfo.PostFormats"/>.
/// </para>
/// </remarks>
public static class ServerFeatures {
    // Each Mastodon feature: the version that added it, and the API version, where it has one.
    private static readonly Dictionary<ServerFeature, (FeatureGate Gate, int? ApiVersion)> Mastodon =
        new() {
            [ServerFeature.Conversations] = (FeatureGate.Since(2, 6), null),
            [ServerFeature.ScheduledStatuses] = (FeatureGate.Since(2, 7), null),
            [ServerFeature.Polls] = (FeatureGate.Since(2, 8), null),
            [ServerFeature.Markers] = (FeatureGate.Since(3), null),
            [ServerFeature.Directory] = (FeatureGate.Since(3), null),
            [ServerFeature.FeaturedTags] = (FeatureGate.Since(3), null),
            [ServerFeature.Bookmarks] = (FeatureGate.Since(3, 1), null),
            [ServerFeature.MediaV2] = (FeatureGate.Since(3, 1, 3), null),
            [ServerFeature.AccountNotes] = (FeatureGate.Since(3, 2), null),
            [ServerFeature.MuteDuration] = (FeatureGate.Since(3, 3), null),
            [ServerFeature.FollowNotify] = (FeatureGate.Since(3, 3), null),
            [ServerFeature.StreamingMultiplex] = (FeatureGate.Since(3, 3), null),
            [ServerFeature.AccountLookup] = (FeatureGate.Since(3, 4), null),
            [ServerFeature.SuggestionsV2] = (FeatureGate.Since(3, 4), null),
            [ServerFeature.Edit] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.FamiliarFollowers] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.RemoveFromFollowers] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.TrendingStatusesAndLinks] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.InstanceV2] = (FeatureGate.Since(4), null),
            [ServerFeature.FiltersV2] = (FeatureGate.Since(4), null),
            [ServerFeature.Translation] = (FeatureGate.Since(4), null),
            [ServerFeature.FollowedTags] = (FeatureGate.Since(4), null),
            [ServerFeature.FollowLanguages] = (FeatureGate.Since(4), null),
            [ServerFeature.ExclusiveLists] = (FeatureGate.Since(4, 2), null),
            [ServerFeature.GroupedNotifications] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.NotificationPolicy] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.UnreadCount] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.MultipleAccountsAndStatuses] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.LinkTimeline] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.AuthorizationServerMetadata] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.QuotesRead] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.Endorsements] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.FeatureTagsByName] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.FilterBlur] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.DeleteMedia] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.OAuthUserInfo] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.QuotesWrite] = (FeatureGate.Since(4, 5), 7),
            [ServerFeature.ContextAsyncRefresh] = (FeatureGate.Since(4, 5), null),
            [ServerFeature.ProfileApi] = (FeatureGate.Since(4, 6), 10),
            [ServerFeature.NotificationSupportedTypes] = (FeatureGate.Since(4, 6), 10),
            [ServerFeature.ExcludeDirect] = (FeatureGate.Since(4, 6), 10),
            [ServerFeature.AnnualReportGeneration] = (FeatureGate.Since(4, 6), 8),
            [ServerFeature.Collections] = (FeatureGate.Since(4, 6), 10),
            [ServerFeature.ImageDescriptions] = (FeatureGate.Since(4, 6, 1), 11),
            [ServerFeature.HomeTimelineFilters] = (FeatureGate.Since(5), 12),
            [ServerFeature.OAuthSignUp] = (FeatureGate.Since(5), 12),
            [ServerFeature.AccountState] = (FeatureGate.Since(5), 12),
            [ServerFeature.AnnouncementReactionsSwitch] = (FeatureGate.Since(5), 12),
            [ServerFeature.AdminServerChecks] = (FeatureGate.Since(5), 12),
            [ServerFeature.WebPush] = (FeatureGate.Since(2, 4), null),
            [ServerFeature.StandardWebPush] = (FeatureGate.Since(4, 4), null),
            [ServerFeature.Announcements] = (FeatureGate.Since(3, 1), null),
            [ServerFeature.AnnualReports] = (FeatureGate.Since(4, 3), null),
            [ServerFeature.FiltersV1] = (FeatureGate.Always, null),
            [ServerFeature.AdminAccounts] = (FeatureGate.Since(2, 9, 1), null),
            [ServerFeature.AdminReports] = (FeatureGate.Since(2, 9, 1), null),
            [ServerFeature.AdminAccountsV2] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.AdminReportsUnresolvedFilter] = (FeatureGate.Since(4, 6), 10),
            [ServerFeature.AdminDomainBlocks] = (FeatureGate.Since(4), null),
            [ServerFeature.AdminDomainAllows] = (FeatureGate.Since(4), null),
            [ServerFeature.AdminEmailDomainBlocks] = (FeatureGate.Since(4), null),
            [ServerFeature.AdminIpBlocks] = (FeatureGate.Since(4), null),
            [ServerFeature.AdminCanonicalEmailBlocks] = (FeatureGate.Since(4), null),
            [ServerFeature.AdminTrends] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.AdminTrendsReview] = (FeatureGate.Since(4, 2), null),
            [ServerFeature.AdminTags] = (FeatureGate.Since(4, 2), null),
            [ServerFeature.AdminMetrics] = (FeatureGate.Since(3, 5), null),
            [ServerFeature.AdminRetention] = (FeatureGate.Since(3, 5), null),
        };

    // Features of other servers that Mastodon itself lacks.
    private static readonly HashSet<ServerFeature> NotMastodon = [
        ServerFeature.EmojiReactions,
        ServerFeature.Chats,
        ServerFeature.BubbleTimeline,
        ServerFeature.LocalOnlyPosts,
        ServerFeature.ExpiringPosts,
        ServerFeature.InteractionPolicies,
    ];

    // The table of each server other than Mastodon, from its own sources (named in each table).
    private static readonly Dictionary<ServerSoftware, IReadOnlyDictionary<ServerFeature, FeatureGate>> OtherServers =
        new() {
            [ServerSoftware.Akkoma] = AkkomaFeatures.Gates,
            [ServerSoftware.Fedibird] = FedibirdFeatures.Gates,
            [ServerSoftware.Friendica] = FriendicaFeatures.Gates,
            [ServerSoftware.GoToSocial] = GoToSocialFeatures.Gates,
            [ServerSoftware.IceshrimpNet] = IceshrimpNetFeatures.Gates,
            [ServerSoftware.Mitra] = MitraFeatures.Gates,
            [ServerSoftware.Pixelfed] = PixelfedFeatures.Gates,
            [ServerSoftware.Pleroma] = PleromaFeatures.Gates,
            [ServerSoftware.Sharkey] = SharkeyFeatures.Gates,
        };

    /// <summary>Gets whether a server supports a feature.</summary>
    /// <param name="server">The server, as <see cref="ServerDetector"/> found it.</param>
    /// <param name="feature">The feature.</param>
    /// <returns>
    /// <see cref="FeatureSupport.Supported"/>, <see cref="FeatureSupport.Unsupported"/>, or
    /// <see cref="FeatureSupport.Unknown"/> when the library cannot tell.
    /// </returns>
    public static FeatureSupport Get(ServerInfo server, ServerFeature feature) {
        ArgumentNullException.ThrowIfNull(server);

        if (feature == ServerFeature.PostFormats) {
            return GetPostFormats(server);
        }

        if (server.Software == ServerSoftware.Mastodon) {
            return GetMastodon(server, feature);
        }

        // Fedibird, a Mastodon fork, is answered by its Mastodon API version where it reports one
        // (it does not yet), as Mastodon is, and by its own table otherwise.
        if (server.Software == ServerSoftware.Fedibird
            && Mastodon.TryGetValue(feature, out var mastodonGate) && mastodonGate.ApiVersion is { } apiVersion
            && server.MastodonApiVersion is { } serverApiVersion) {
            return serverApiVersion >= apiVersion ? FeatureSupport.Supported : FeatureSupport.Unsupported;
        }

        return OtherServers.TryGetValue(server.Software, out var table) && table.TryGetValue(feature, out var gate)
            ? gate.Evaluate(server.Version)
            : FeatureSupport.Unknown;
    }

    /// <summary>
    /// Gets whether a server is known to support a feature: true only for
    /// <see cref="FeatureSupport.Supported"/>, for a caller that hides what is not known.
    /// </summary>
    /// <param name="server">The server, as <see cref="ServerDetector"/> found it.</param>
    /// <param name="feature">The feature.</param>
    /// <returns>Whether the server supports the feature.</returns>
    public static bool IsSupported(ServerInfo server, ServerFeature feature) =>
        Get(server, feature) == FeatureSupport.Supported;

    private static FeatureSupport GetMastodon(ServerInfo server, ServerFeature feature) {
        if (NotMastodon.Contains(feature)) {
            // Mastodon itself has none of them; a fork, known by its build label, may.
            return server.Version switch {
                { Build: null } => FeatureSupport.Unsupported,
                { Build: { } build } when IsFork(build, "glitch") =>
                    GlitchSocFeatures.Gates.TryGetValue(feature, out var glitch)
                        ? glitch.Evaluate(server.Version)
                        : FeatureSupport.Unknown,
                { Build: { } build } when IsFork(build, "hometown") =>
                    HometownFeatures.Gates.TryGetValue(feature, out var hometown)
                        ? hometown.Evaluate(server.Version)
                        : FeatureSupport.Unknown,
                _ => FeatureSupport.Unknown,
            };
        }

        if (!Mastodon.TryGetValue(feature, out var gate)) {
            return FeatureSupport.Unknown;
        }

        if (gate.ApiVersion is { } apiVersion && server.MastodonApiVersion is { } serverApiVersion) {
            return serverApiVersion >= apiVersion ? FeatureSupport.Supported : FeatureSupport.Unsupported;
        }

        return gate.Gate.Evaluate(server.Version);
    }

    // A build label names a fork when it is the fork's name, or starts with it and a hyphen or a
    // dot (hometown-1.1.2).
    private static bool IsFork(string build, string fork) =>
        build.StartsWith(fork, StringComparison.OrdinalIgnoreCase)
        && (build.Length == fork.Length || build[fork.Length] is '-' or '.');

    private static FeatureSupport GetPostFormats(ServerInfo server) {
        if (server.PostFormats.Count == 0) {
            return FeatureSupport.Unknown;
        }

        return server.PostFormats.Any(format => format != StatusContentType.PlainText)
            ? FeatureSupport.Supported
            : FeatureSupport.Unsupported;
    }
}
