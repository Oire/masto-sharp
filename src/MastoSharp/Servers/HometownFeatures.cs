namespace Oire.MastoSharp.Servers;

/// <summary>
/// Hometown's own features, beyond Mastodon's (which <see cref="ServerFeatures"/> answers by
/// version, as on Mastodon). A Hometown server reports Mastodon's version with the build label
/// <c>hometown-…</c> (<c>4.4.10+hometown-1.1.2</c>), and the gates below compare that Mastodon
/// version.
/// </summary>
/// <remarks>
/// Sources, read on 2026-12-04 from <c>hometown-fork/hometown</c> on GitHub: branch
/// <c>hometown-dev</c> (its latest release is <c>v4.7.7+hometown-1.4.2</c>), its
/// <c>config/routes/api.rb</c> and <c>Api::V1::StatusesController</c>, and the same controller at
/// the tag <c>v1.0.0+2.9.3</c>, its first release.
/// </remarks>
internal static class HometownFeatures {
    /// <summary>Gets the gate of each feature a source settles.</summary>
    public static IReadOnlyDictionary<ServerFeature, FeatureGate> Gates { get; } =
        new Dictionary<ServerFeature, FeatureGate> {
            // Api::V1::StatusesController takes local_only on posting at v1.0.0+2.9.3 and on
            // hometown-dev; releases before the build label existed report no label, so every
            // server this table is read for has it.
            [ServerFeature.LocalOnlyPosts] = FeatureGate.Always,

            // config/routes/api.rb: reactions only on announcements, none on statuses; no chats,
            // no bubble timeline, no interaction policy defaults or requests.
            [ServerFeature.EmojiReactions] = FeatureGate.Never,
            [ServerFeature.Chats] = FeatureGate.Never,
            [ServerFeature.BubbleTimeline] = FeatureGate.Never,
            [ServerFeature.InteractionPolicies] = FeatureGate.Never,

            // Api::V1::StatusesController: expires_in only inside poll; posts do not expire.
            [ServerFeature.ExpiringPosts] = FeatureGate.Never,
        };
}
