namespace Oire.MastoSharp.Servers;

/// <summary>
/// glitch-soc's own features, beyond Mastodon's (which <see cref="ServerFeatures"/> answers by
/// version, as on Mastodon). A glitch-soc server reports Mastodon's version with the build label
/// <c>glitch</c> (<c>5.0.0+glitch</c>), and the gates below compare that Mastodon version.
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>glitch-soc/mastodon</c> on GitHub, branch <c>main</c> (5.1.0
/// in development): <c>config/routes/api.rb</c> and <c>Api::V1::StatusesController</c>, and pull
/// request 3364.
/// </remarks>
internal static class GlitchSocFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // config/routes/api.rb: reactions only on announcements, none on statuses.
            [ServerFeature.EmojiReactions] = FeatureGate.Never,

            // config/routes/api.rb: no chats, no bubble timeline (timelines: direct, home, public,
            // link, tag, list), no interaction policy defaults or requests.
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Api::V1::StatusesController: expires_in only inside poll; posts do not expire.
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,

            // Pull request 3364 ("Deprecate eye emoji in favor of a bespoke API parameter", merged
            // 2026-01-27 while main was 4.6.0-alpha.3) added local_only to POST /api/v1/statuses.
            // Before it a post was made local-only by an eye emoji at the end of its text, and
            // Status.local_only was already sent.
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Since(4, 6, 0),
        };
}
