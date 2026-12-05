using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Tests.Servers;

public class ServerFeaturesTests {
    [Theory]
    [InlineData("4.2.9", FeatureSupport.Unsupported)]
    [InlineData("4.3.0", FeatureSupport.Supported)]
    [InlineData("4.3.0-beta.1", FeatureSupport.Supported)]
    [InlineData("4.3.0-nightly.2024-08-01", FeatureSupport.Supported)]
    [InlineData("4.4.10+hometown-1.1.2", FeatureSupport.Supported)]
    public void GroupedNotifications_AreGatedAt430(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Mastodon(version), ServerFeature.GroupedNotifications).Should().Be(expected);

    [Theory]
    [InlineData(9, FeatureSupport.Unsupported)]
    [InlineData(10, FeatureSupport.Supported)]
    [InlineData(12, FeatureSupport.Supported)]
    public void TheProfileApi_IsGatedAtApiVersion10(int apiVersion, FeatureSupport expected) =>
        ServerFeatures.Get(Mastodon("4.6.0", apiVersion), ServerFeature.ProfileApi).Should().Be(expected);

    [Fact]
    public void TheApiVersion_WinsOverTheVersion() =>
        ServerFeatures.Get(Mastodon("5.0.0", 11), ServerFeature.HomeTimelineFilters)
            .Should().Be(FeatureSupport.Unsupported);

    [Fact]
    public void WithoutAnApiVersion_TheVersionDecides() {
        ServerFeatures.Get(Mastodon("4.6.0"), ServerFeature.ProfileApi).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(Mastodon("4.5.2"), ServerFeature.ProfileApi).Should().Be(FeatureSupport.Unsupported);
    }

    [Theory]
    [InlineData("4.6.0", FeatureSupport.Unsupported)]
    [InlineData("4.6.1", FeatureSupport.Supported)]
    public void ImageDescriptions_AreGatedAt461(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Mastodon(version), ServerFeature.ImageDescriptions).Should().Be(expected);

    [Theory]
    [InlineData("3.4.10", FeatureSupport.Unsupported)]
    [InlineData("3.5.0", FeatureSupport.Supported)]
    public void TheAdminAccountListV2_IsGatedAt350(string version, FeatureSupport expected) {
        ServerFeatures.Get(Mastodon(version), ServerFeature.AdminAccountsV2).Should().Be(expected);
        ServerFeatures.Get(Mastodon(version), ServerFeature.AdminAccounts).Should().Be(FeatureSupport.Supported);
    }

    [Theory]
    [InlineData(9, FeatureSupport.Unsupported)]
    [InlineData(10, FeatureSupport.Supported)]
    public void TheUnresolvedReportsFilter_IsGatedAtApiVersion10(int apiVersion, FeatureSupport expected) =>
        ServerFeatures.Get(Mastodon("4.6.0", apiVersion), ServerFeature.AdminReportsUnresolvedFilter)
            .Should().Be(expected);

    [Theory]
    [InlineData("4.1.4", FeatureSupport.Unsupported)]
    [InlineData("4.2.0", FeatureSupport.Supported)]
    public void ReviewingTrends_IsGatedAt420(string version, FeatureSupport expected) {
        ServerFeatures.Get(Mastodon(version), ServerFeature.AdminTrendsReview).Should().Be(expected);
        ServerFeatures.Get(Mastodon(version), ServerFeature.AdminTrends).Should().Be(FeatureSupport.Supported);
    }

    [Fact]
    public void FiltersV1_AreOnEveryMastodon() =>
        ServerFeatures.Get(Mastodon("2.0.0"), ServerFeature.FiltersV1).Should().Be(FeatureSupport.Supported);

    [Fact]
    public void AMastodonWithoutAVersion_IsUnknown() =>
        ServerFeatures.Get(Mastodon(null), ServerFeature.Polls).Should().Be(FeatureSupport.Unknown);

    [Fact]
    public void EveryMastodonFeature_IsAnswered() {
        var server = Mastodon("5.0.0", 12);

        foreach (var feature in Enum.GetValues<ServerFeature>().Where(feature => feature != ServerFeature.PostFormats)) {
            ServerFeatures.Get(server, feature).Should().NotBe(FeatureSupport.Unknown, feature.ToString());
        }
    }

    [Theory]
    [InlineData(ServerFeature.EmojiReactions)]
    [InlineData(ServerFeature.Chats)]
    [InlineData(ServerFeature.BubbleTimeline)]
    [InlineData(ServerFeature.LocalOnlyPosts)]
    [InlineData(ServerFeature.ExpiringPosts)]
    [InlineData(ServerFeature.InteractionPolicies)]
    public void TheOtherServersFeatures_AreUnsupportedOnMastodon_AndUnknownOnAnUnknownFork(ServerFeature feature) {
        ServerFeatures.Get(Mastodon("5.0.0"), feature).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(Mastodon("5.0.0+examplefork"), feature).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Mastodon("5.0.0+glitchy"), feature).Should().Be(FeatureSupport.Unknown);
    }

    [Theory]
    [InlineData("4.5.9+glitch", FeatureSupport.Unsupported)]
    [InlineData("4.6.0+glitch", FeatureSupport.Supported)]
    [InlineData("4.6.0-alpha.3+glitch", FeatureSupport.Supported)]
    public void GlitchSoc_LocalOnlyPosts_AreGatedAt460(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Mastodon(version), ServerFeature.LocalOnlyPosts).Should().Be(expected);

    [Fact]
    public void GlitchSoc_HasMastodonsFeatures_AndNoReactionsOnPosts() {
        var server = Mastodon("5.0.0+glitch", 12);

        ServerFeatures.Get(server, ServerFeature.HomeTimelineFilters).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(server, ServerFeature.EmojiReactions).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(Mastodon("4.2.0+glitch"), ServerFeature.GroupedNotifications)
            .Should().Be(FeatureSupport.Unsupported);
    }

    [Theory]
    [InlineData("4.4.10+hometown-1.1.2")]
    [InlineData("3.5.5+hometown-1.0.8")]
    [InlineData("4.7.7+Hometown-1.4.2")]
    public void Hometown_HasLocalOnlyPosts_InEveryVersion(string version) {
        ServerFeatures.Get(Mastodon(version), ServerFeature.LocalOnlyPosts).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(Mastodon(version), ServerFeature.Chats).Should().Be(FeatureSupport.Unsupported);
    }

    [Theory]
    [InlineData("0.16.3", FeatureSupport.Unsupported)]
    [InlineData("0.17.0", FeatureSupport.Supported)]
    [InlineData("0.17.0-rc1", FeatureSupport.Supported)]
    [InlineData("0.20.1+git-abc1234", FeatureSupport.Supported)]
    public void GoToSocial_InteractionPolicies_AreGatedAt0170(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.GoToSocial, version), ServerFeature.InteractionPolicies)
            .Should().Be(expected);

    [Fact]
    public void GoToSocial_AnswersFromItsTable() {
        var server = Server(ServerSoftware.GoToSocial, "0.22.3");

        ServerFeatures.Get(server, ServerFeature.GroupedNotifications).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.TrendingStatusesAndLinks).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.RemoveFromFollowers).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(server, ServerFeature.Directory).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(Server(ServerSoftware.GoToSocial, "0.21.2"), ServerFeature.Directory)
            .Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(Server(ServerSoftware.GoToSocial, null), ServerFeature.Directory)
            .Should().Be(FeatureSupport.Unknown);
    }

    [Theory]
    [InlineData("2.20.0", FeatureSupport.Unsupported)]
    [InlineData("2.21.0", FeatureSupport.Supported)]
    [InlineData("6.1.0", FeatureSupport.Supported)]
    public void Mitra_EmojiReactions_AreGatedAt2210(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Mitra, version), ServerFeature.EmojiReactions).Should().Be(expected);

    [Fact]
    public void Mitra_AnswersFromItsTable() {
        var server = Server(ServerSoftware.Mitra, "6.1.0");

        ServerFeatures.Get(server, ServerFeature.ScheduledStatuses).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.FiltersV2).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.Edit).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Mitra, "3.13.0"), ServerFeature.Markers)
            .Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Mitra, "3.14.0"), ServerFeature.Markers)
            .Should().Be(FeatureSupport.Supported);
    }

    [Theory]
    [InlineData("3.0.0", FeatureSupport.Unsupported)]
    [InlineData("3.0.0-12-gabc1234-develop", FeatureSupport.Unsupported)]
    [InlineData("3.1.0", FeatureSupport.Supported)]
    [InlineData("3.1.0-0-gabc1234", FeatureSupport.Supported)]
    [InlineData("2.7.2 (compatible; Akkoma 3.15.2)", FeatureSupport.Supported)]
    public void Akkoma_TheBubbleTimeline_IsGatedAt310(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Akkoma, version), ServerFeature.BubbleTimeline).Should().Be(expected);

    [Theory]
    [InlineData("3.0.0-5-gabc1234", FeatureSupport.Unknown)]
    [InlineData("3.1.0", FeatureSupport.Unsupported)]
    [InlineData("3.20.1-3-gdef5678-develop", FeatureSupport.Unsupported)]
    public void Akkoma_Chats_WereRemovedIn310(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Akkoma, version), ServerFeature.Chats).Should().Be(expected);

    [Fact]
    public void Akkoma_AnswersFromItsTable() {
        var server = Server(ServerSoftware.Akkoma, "3.20.1");

        ServerFeatures.Get(server, ServerFeature.GroupedNotifications).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.StreamingMultiplex).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.LocalOnlyPosts).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(Server(ServerSoftware.Akkoma, "3.18.0-2-gabc1234"), ServerFeature.ExclusiveLists)
            .Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(Server(ServerSoftware.Akkoma, "3.19.0-0-gabc1234"), ServerFeature.ExclusiveLists)
            .Should().Be(FeatureSupport.Supported);
    }

    [Theory]
    [InlineData("2.10.0", FeatureSupport.Unsupported)]
    [InlineData("2.11.0", FeatureSupport.Supported)]
    [InlineData("2.11.0-123-gabc1234-develop", FeatureSupport.Supported)]
    public void Pleroma_GroupedNotifications_AreGatedAt2110(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Pleroma, version), ServerFeature.GroupedNotifications)
            .Should().Be(expected);

    [Fact]
    public void Pleroma_AnswersFromItsTable() {
        var server = Server(ServerSoftware.Pleroma, "2.12.0");

        ServerFeatures.Get(server, ServerFeature.Chats).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(Server(ServerSoftware.Pleroma, "2.2.2"), ServerFeature.Chats)
            .Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.BubbleTimeline).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.QuotesWrite).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Pleroma, "0.9.9"), ServerFeature.Bookmarks)
            .Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Pleroma, "1.0.0"), ServerFeature.Bookmarks)
            .Should().Be(FeatureSupport.Supported);
    }

    [Theory]
    [InlineData("2024.02", FeatureSupport.Unsupported)]
    [InlineData("2024.03", FeatureSupport.Supported)]
    [InlineData("2026.05-1", FeatureSupport.Supported)]
    public void Friendica_AccountLookup_IsGatedAt202403(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Friendica, version), ServerFeature.AccountLookup)
            .Should().Be(expected);

    [Fact]
    public void Friendica_AnswersFromItsTable() {
        var server = Server(ServerSoftware.Friendica, "2026.05");

        ServerFeatures.Get(server, ServerFeature.FiltersV1).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.Polls).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(server, ServerFeature.EmojiReactions).Should().Be(FeatureSupport.Unknown);
    }

    [Theory]
    [InlineData("0.12.5", FeatureSupport.Unsupported)]
    [InlineData("0.12.6", FeatureSupport.Supported)]
    public void Pixelfed_RemoveFromFollowers_IsGatedAt0126(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Pixelfed, version), ServerFeature.RemoveFromFollowers)
            .Should().Be(expected);

    [Fact]
    public void Pixelfed_AnswersFromItsTable() {
        var server = Server(ServerSoftware.Pixelfed, "0.15.2");

        ServerFeatures.Get(server, ServerFeature.Announcements).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.FiltersV2).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Pixelfed, "0.14.1"), ServerFeature.Conversations)
            .Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Pixelfed, "0.14.2"), ServerFeature.Conversations)
            .Should().Be(FeatureSupport.Supported);
    }

    [Theory]
    [InlineData("2025.1-beta5.patch3.security4", FeatureSupport.Unsupported)]
    [InlineData("2026.1-beta", FeatureSupport.Supported)]
    [InlineData("2026.1.4-beta", FeatureSupport.Supported)]
    public void IceshrimpNet_TheBubbleTimeline_IsGatedAt20261(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.IceshrimpNet, version), ServerFeature.BubbleTimeline)
            .Should().Be(expected);

    [Fact]
    public void IceshrimpNet_AnswersFromItsTable() {
        var server = Server(ServerSoftware.IceshrimpNet, "2026.1.4-beta");

        ServerFeatures.Get(server, ServerFeature.FiltersV1).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.ProfileApi).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.IceshrimpNet, "2024.1-beta4"), ServerFeature.RemoveFromFollowers)
            .Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.IceshrimpNet, "2025.1-beta5"), ServerFeature.RemoveFromFollowers)
            .Should().Be(FeatureSupport.Supported);
    }

    [Theory]
    [InlineData("2023.9.0", FeatureSupport.Unknown)]
    [InlineData("2023.9.1", FeatureSupport.Supported)]
    [InlineData("2025.4.8", FeatureSupport.Supported)]
    public void Sharkey_EmojiReactions_AreKnownFrom202391(string version, FeatureSupport expected) =>
        ServerFeatures.Get(Server(ServerSoftware.Sharkey, version), ServerFeature.EmojiReactions)
            .Should().Be(expected);

    [Fact]
    public void Sharkey_AnswersFromItsTable_AndFirefishIsUnknown() {
        var server = Server(ServerSoftware.Sharkey, "2025.4.8");

        ServerFeatures.Get(server, ServerFeature.StreamingMultiplex).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.ScheduledStatuses).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Firefish, "1.0.5"), ServerFeature.StreamingMultiplex)
            .Should().Be(FeatureSupport.Unknown);
    }

    [Fact]
    public void Fedibird_AnswersFromItsCode_WhateverItsVersion() {
        var server = Server(ServerSoftware.Fedibird, "0.1");

        ServerFeatures.Get(server, ServerFeature.EmojiReactions).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(server, ServerFeature.Polls).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(server, ServerFeature.GroupedNotifications).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.QuotesWrite).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(server, ServerFeature.ExpiringPosts).Should().Be(FeatureSupport.Supported);
        // Every feature of its table is settled; only the post formats, without an instance
        // document, are unknown.
        ServerFeatures.Get(server, ServerFeature.PostFormats).Should().Be(FeatureSupport.Unknown);
    }

    [Fact]
    public void AnUnknownSoftware_IsAlwaysUnknown() {
        var server = Server(new ServerSoftware("examplesoft"), "5.0.0") with { MastodonApiVersion = 12 };

        ServerFeatures.Get(server, ServerFeature.Polls).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Unidentified, "5.0.0"), ServerFeature.Polls)
            .Should().Be(FeatureSupport.Unknown);
    }

    [Fact]
    public void Fedibird_IsAnsweredByItsMastodonApiVersion_WhenItReportsOne() {
        var withApiVersion = Server(ServerSoftware.Fedibird, "0.1") with { MastodonApiVersion = 7 };

        ServerFeatures.Get(withApiVersion, ServerFeature.QuotesWrite).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(withApiVersion, ServerFeature.ProfileApi).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(withApiVersion, ServerFeature.Polls).Should().Be(FeatureSupport.Supported);
    }

    [Fact]
    public void PostFormats_AreReadFromTheServersList_OnEveryServer() {
        var markdown = Server(ServerSoftware.GoToSocial, "0.20.1") with {
            PostFormats = [StatusContentType.PlainText, StatusContentType.Markdown],
        };
        var plainOnly = Server(ServerSoftware.Mastodon, "5.0.0") with { PostFormats = [StatusContentType.PlainText] };
        var none = Server(ServerSoftware.Mastodon, "5.0.0");

        ServerFeatures.Get(markdown, ServerFeature.PostFormats).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(plainOnly, ServerFeature.PostFormats).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(none, ServerFeature.PostFormats).Should().Be(FeatureSupport.Unknown);
    }

    [Fact]
    public void PostFormats_AreNeverAnsweredFromAServersTable() {
        ServerSoftware[] servers = [
            ServerSoftware.GoToSocial, ServerSoftware.Akkoma, ServerSoftware.Pleroma, ServerSoftware.Friendica,
            ServerSoftware.Mitra, ServerSoftware.IceshrimpNet, ServerSoftware.Sharkey, ServerSoftware.Pixelfed,
            ServerSoftware.Fedibird,
        ];

        foreach (var software in servers) {
            var server = Server(software, "9999.0.0");
            var plainOnly = server with { PostFormats = [StatusContentType.PlainText] };

            ServerFeatures.Get(server, ServerFeature.PostFormats).Should().Be(FeatureSupport.Unknown, software.Value);
            ServerFeatures.Get(plainOnly, ServerFeature.PostFormats)
                .Should().Be(FeatureSupport.Unsupported, software.Value);
        }
    }

    [Fact]
    public void IsSupported_IsTrueOnlyForSupported() {
        ServerFeatures.IsSupported(Mastodon("4.3.0"), ServerFeature.GroupedNotifications).Should().BeTrue();
        ServerFeatures.IsSupported(Mastodon("4.2.0"), ServerFeature.GroupedNotifications).Should().BeFalse();
        ServerFeatures.IsSupported(Mastodon(null), ServerFeature.GroupedNotifications).Should().BeFalse();
    }

    private static ServerInfo Mastodon(string? version, int? apiVersion = null) =>
        Server(ServerSoftware.Mastodon, version) with { MastodonApiVersion = apiVersion };

    private static ServerInfo Server(ServerSoftware software, string? version) =>
        new() {
            Software = software,
            SoftwareName = software.Value,
            Version = ServerVersion.TryParse(version, out var parsed) ? parsed : null,
            RawVersion = version ?? string.Empty,
            ApiBaseUri = new Uri("https://social.example.com/"),
        };
}
