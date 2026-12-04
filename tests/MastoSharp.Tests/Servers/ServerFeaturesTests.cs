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
    public void TheOtherServersFeatures_AreUnsupportedOnMastodon_AndUnknownOnAFork(ServerFeature feature) {
        ServerFeatures.Get(Mastodon("5.0.0"), feature).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(Mastodon("5.0.0+glitch"), feature).Should().Be(FeatureSupport.Unknown);
    }

    [Fact]
    public void TheOtherServers_AreUnknown() {
        var server = Server(ServerSoftware.GoToSocial, "0.20.1");

        foreach (var feature in Enum.GetValues<ServerFeature>().Where(feature => feature != ServerFeature.PostFormats)) {
            ServerFeatures.Get(server, feature).Should().Be(FeatureSupport.Unknown);
        }
    }

    [Fact]
    public void AnUnknownSoftware_IsAlwaysUnknown() {
        var server = Server(new ServerSoftware("examplesoft"), "5.0.0") with { MastodonApiVersion = 12 };

        ServerFeatures.Get(server, ServerFeature.Polls).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Unidentified, "5.0.0"), ServerFeature.Polls)
            .Should().Be(FeatureSupport.Unknown);
    }

    [Fact]
    public void Fedibird_IsAnsweredByItsMastodonApiVersion() {
        var withApiVersion = Server(ServerSoftware.Fedibird, "0.1") with { MastodonApiVersion = 7 };

        ServerFeatures.Get(withApiVersion, ServerFeature.QuotesWrite).Should().Be(FeatureSupport.Supported);
        ServerFeatures.Get(withApiVersion, ServerFeature.ProfileApi).Should().Be(FeatureSupport.Unsupported);
        ServerFeatures.Get(withApiVersion, ServerFeature.Polls).Should().Be(FeatureSupport.Unknown);
        ServerFeatures.Get(Server(ServerSoftware.Fedibird, "0.1"), ServerFeature.QuotesWrite)
            .Should().Be(FeatureSupport.Unknown);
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
