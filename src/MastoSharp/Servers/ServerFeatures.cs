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
    private static readonly Dictionary<ServerFeature, (int Major, int Minor, int Patch, int? ApiVersion)> Mastodon =
        new() {
            [ServerFeature.Conversations] = (2, 6, 0, null),
            [ServerFeature.ScheduledStatuses] = (2, 7, 0, null),
            [ServerFeature.Polls] = (2, 8, 0, null),
            [ServerFeature.Markers] = (3, 0, 0, null),
            [ServerFeature.Directory] = (3, 0, 0, null),
            [ServerFeature.FeaturedTags] = (3, 0, 0, null),
            [ServerFeature.Bookmarks] = (3, 1, 0, null),
            [ServerFeature.MediaV2] = (3, 1, 3, null),
            [ServerFeature.AccountNotes] = (3, 2, 0, null),
            [ServerFeature.MuteDuration] = (3, 3, 0, null),
            [ServerFeature.FollowNotify] = (3, 3, 0, null),
            [ServerFeature.StreamingMultiplex] = (3, 3, 0, null),
            [ServerFeature.AccountLookup] = (3, 4, 0, null),
            [ServerFeature.SuggestionsV2] = (3, 4, 0, null),
            [ServerFeature.Edit] = (3, 5, 0, null),
            [ServerFeature.FamiliarFollowers] = (3, 5, 0, null),
            [ServerFeature.RemoveFromFollowers] = (3, 5, 0, null),
            [ServerFeature.TrendingStatusesAndLinks] = (3, 5, 0, null),
            [ServerFeature.InstanceV2] = (4, 0, 0, null),
            [ServerFeature.FiltersV2] = (4, 0, 0, null),
            [ServerFeature.Translation] = (4, 0, 0, null),
            [ServerFeature.FollowedTags] = (4, 0, 0, null),
            [ServerFeature.FollowLanguages] = (4, 0, 0, null),
            [ServerFeature.ExclusiveLists] = (4, 2, 0, null),
            [ServerFeature.GroupedNotifications] = (4, 3, 0, null),
            [ServerFeature.NotificationPolicy] = (4, 3, 0, null),
            [ServerFeature.UnreadCount] = (4, 3, 0, null),
            [ServerFeature.MultipleAccountsAndStatuses] = (4, 3, 0, null),
            [ServerFeature.LinkTimeline] = (4, 3, 0, null),
            [ServerFeature.AuthorizationServerMetadata] = (4, 3, 0, null),
            [ServerFeature.QuotesRead] = (4, 4, 0, null),
            [ServerFeature.Endorsements] = (4, 4, 0, null),
            [ServerFeature.FeatureTagsByName] = (4, 4, 0, null),
            [ServerFeature.FilterBlur] = (4, 4, 0, null),
            [ServerFeature.DeleteMedia] = (4, 4, 0, null),
            [ServerFeature.OAuthUserInfo] = (4, 4, 0, null),
            [ServerFeature.QuotesWrite] = (4, 5, 0, 7),
            [ServerFeature.ContextAsyncRefresh] = (4, 5, 0, null),
            [ServerFeature.ProfileApi] = (4, 6, 0, 10),
            [ServerFeature.NotificationSupportedTypes] = (4, 6, 0, 10),
            [ServerFeature.ExcludeDirect] = (4, 6, 0, 10),
            [ServerFeature.AnnualReportGeneration] = (4, 6, 0, 8),
            [ServerFeature.Collections] = (4, 6, 0, 10),
            [ServerFeature.ImageDescriptions] = (4, 6, 1, 11),
            [ServerFeature.HomeTimelineFilters] = (5, 0, 0, 12),
            [ServerFeature.OAuthSignUp] = (5, 0, 0, 12),
            [ServerFeature.AccountState] = (5, 0, 0, 12),
            [ServerFeature.AnnouncementReactionsSwitch] = (5, 0, 0, 12),
            [ServerFeature.AdminServerChecks] = (5, 0, 0, 12),
            [ServerFeature.WebPush] = (2, 4, 0, null),
            [ServerFeature.StandardWebPush] = (4, 4, 0, null),
            [ServerFeature.Announcements] = (3, 1, 0, null),
            [ServerFeature.AnnualReports] = (4, 3, 0, null),
            [ServerFeature.FiltersV1] = (0, 0, 0, null),
            [ServerFeature.AdminAccounts] = (2, 9, 1, null),
            [ServerFeature.AdminReports] = (2, 9, 1, null),
            [ServerFeature.AdminAccountsV2] = (3, 5, 0, null),
            [ServerFeature.AdminReportsUnresolvedFilter] = (4, 6, 0, 10),
            [ServerFeature.AdminDomainBlocks] = (4, 0, 0, null),
            [ServerFeature.AdminDomainAllows] = (4, 0, 0, null),
            [ServerFeature.AdminEmailDomainBlocks] = (4, 0, 0, null),
            [ServerFeature.AdminIpBlocks] = (4, 0, 0, null),
            [ServerFeature.AdminCanonicalEmailBlocks] = (4, 0, 0, null),
            [ServerFeature.AdminTrends] = (3, 5, 0, null),
            [ServerFeature.AdminTrendsReview] = (4, 2, 0, null),
            [ServerFeature.AdminTags] = (4, 2, 0, null),
            [ServerFeature.AdminMetrics] = (3, 5, 0, null),
            [ServerFeature.AdminRetention] = (3, 5, 0, null),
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

        if (server.Version is not { } version) {
            return FeatureSupport.Unknown;
        }

        return version.IsAtLeast(gate.Major, gate.Minor, gate.Patch)
            ? FeatureSupport.Supported
            : FeatureSupport.Unsupported;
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
