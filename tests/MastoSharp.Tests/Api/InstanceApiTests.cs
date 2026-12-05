using System.Net;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class InstanceApiTests {
    private const string Base = "https://social.example.com";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_ReadsTheInstanceV2_WithEveryPart() {
        handler.On(HttpMethod.Get, $"{Base}/api/v2/instance").WithFixture("mastodon/instance-v2.json");

        var instance = await Client().Instance.GetAsync();

        AssertRequest("/api/v2/instance");
        instance.Domain.Should().Be("example.com");
        instance.Title.Should().Be("Example Social");
        instance.Version.Should().Be("5.0.0");
        instance.SourceUrl.Should().Be("https://github.com/mastodon/mastodon");
        instance.Description.Should().Be("A small server for tea and trains.");
        instance.Wrapstodon.Should().Be(2026);
        instance.Usage.Users.ActiveMonth.Should().Be(340);

        instance.Thumbnail.Url.Should().EndWith("/original/t1.png");
        instance.Thumbnail.Description.Should().Be("A teapot on a railway platform");
        instance.Thumbnail.Blurhash.Should().NotBeNullOrEmpty();
        instance.Thumbnail.Versions!.Scale1X.Should().EndWith("/@1x/t1.png");
        instance.Thumbnail.Versions.Scale2X.Should().EndWith("/@2x/t1.png");

        instance.Icon.Should().HaveCount(2);
        instance.Icon[1].Size.Should().Be("192x192");
        instance.Icon[1].Src.Should().EndWith("icon-192x192.png");
        instance.Languages.Should().Equal("en", "fr");

        var configuration = instance.Configuration;
        configuration.Urls.Streaming.Should().Be("wss://streaming.example.com");
        configuration.Urls.Status.Should().Be("https://status.example.com");
        configuration.Urls.About.Should().Be("https://social.example.com/about");
        configuration.Urls.PrivacyPolicy.Should().Be("https://social.example.com/privacy-policy");
        configuration.Urls.TermsOfService.Should().BeNull();
        configuration.Vapid!.PublicKey.Should().StartWith("BExample");

        var accounts = configuration.Accounts;
        accounts.MaxDisplayNameLength.Should().Be(30);
        accounts.MaxNoteLength.Should().Be(500);
        accounts.MaxAvatarDescriptionLength.Should().Be(1500);
        accounts.MaxHeaderDescriptionLength.Should().Be(1500);
        accounts.MaxFeaturedTags.Should().Be(10);
        accounts.MaxPinnedStatuses.Should().Be(5);
        accounts.MaxProfileFields.Should().Be(4);
        accounts.ProfileFieldNameLimit.Should().Be(255);
        accounts.ProfileFieldValueLimit.Should().Be(255);

        configuration.Statuses.MaxCharacters.Should().Be(500);
        configuration.Statuses.MaxMediaAttachments.Should().Be(4);
        configuration.Statuses.CharactersReservedPerUrl.Should().Be(23);
        configuration.Statuses.SupportedMimeTypes.Should().BeEmpty();

        var media = configuration.MediaAttachments;
        media.SupportedMimeTypes.Should().Contain("audio/mpeg").And.HaveCount(4);
        media.DescriptionLimit.Should().Be(1500);
        media.ImageSizeLimit.Should().Be(16777216);
        media.ImageMatrixLimit.Should().Be(33177600);
        media.VideoSizeLimit.Should().Be(103809024);
        media.VideoFrameRateLimit.Should().Be(120);
        media.VideoMatrixLimit.Should().Be(8294400);

        configuration.Polls.MaxOptions.Should().Be(4);
        configuration.Polls.MaxCharactersPerOption.Should().Be(50);
        configuration.Polls.MinExpiration.Should().Be(300);
        configuration.Polls.MaxExpiration.Should().Be(2629746);
        configuration.Translation.Enabled.Should().BeTrue();

        var access = configuration.TimelinesAccess!;
        access.LiveFeeds.Local.Should().Be(FeedAccess.Public);
        access.LiveFeeds.Remote.Should().Be(FeedAccess.Authenticated);
        access.HashtagFeeds.Remote.Should().Be(FeedAccess.Public);
        access.TrendingLinkFeeds.Local.Should().Be(FeedAccess.Authenticated);
        access.TrendingLinkFeeds.Remote.Should().Be(FeedAccess.Disabled);
        configuration.LimitedFederation.Should().BeFalse();
        configuration.Collections!.MaxItems.Should().Be(25);
        configuration.Collections.MaxNameLength.Should().Be(40);
        configuration.Collections.MaxDescriptionLength.Should().Be(100);

        var registrations = instance.Registrations;
        registrations.Enabled.Should().BeTrue();
        registrations.ApprovalRequired.Should().BeTrue();
        registrations.ReasonRequired.Should().BeTrue();
        registrations.Message.Should().BeNull();
        registrations.MinAge.Should().Be(16);
        registrations.Url.Should().BeNull();
        registrations.OAuth.Should().BeTrue();

        instance.ApiVersions.Mastodon.Should().Be(12);
        instance.Contact.Email.Should().Be("admin@example.com");
        instance.Contact.Account!.Username.Should().Be("admin");

        instance.Rules.Should().HaveCount(2);
        instance.Rules[0].Hint.Should().Be("No harassment, no slurs.");
        instance.Rules[0].Translations["fr"].Text.Should().Be("Soyez gentils.");
        instance.Rules[1].Translations.Should().BeEmpty();
        instance.Pleroma.Should().BeNull();
    }

    [Fact]
    public async Task Get_FallsBackToV1_MappingItsFields() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance").WithFixture("mastodon/instance-v1.json");

        var instance = await Client().Instance.GetAsync();

        handler.Requests.Select(request => request.Uri.AbsolutePath).Should().Equal("/api/v2/instance", "/api/v1/instance");
        instance.Domain.Should().Be("example.com");
        instance.Title.Should().Be("Example Social");
        instance.Version.Should().Be("3.5.3");
        instance.Description.Should().Be("A small server for tea and trains.");
        instance.Thumbnail.Url.Should().EndWith("/original/t1.png");
        instance.Languages.Should().Equal("en");
        instance.Configuration.Urls.Streaming.Should().Be("wss://streaming.example.com");
        instance.Configuration.Statuses.MaxCharacters.Should().Be(500);
        instance.Configuration.MediaAttachments.VideoFrameRateLimit.Should().Be(60);
        instance.Configuration.Accounts.MaxFeaturedTags.Should().Be(10);
        instance.Registrations.Enabled.Should().BeTrue();
        instance.Registrations.ApprovalRequired.Should().BeFalse();
        instance.Contact.Email.Should().Be("admin@example.com");
        instance.Contact.Account.Should().BeNull();
        instance.Rules.Should().ContainSingle().Which.Text.Should().Be("Be kind.");
        instance.ApiVersions.Mastodon.Should().BeNull();
    }

    [Fact]
    public async Task Get_MapsAkkomasAddressAndExtension() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance").WithFixture("akkoma/instance-v1.json");

        var instance = await Client().Instance.GetAsync();

        instance.Domain.Should().Be("akko.example.org");
        instance.Description.Should().Be("Fish and friends.");
        instance.Pleroma!.Metadata.PostFormats.Should().Contain("text/bbcode");
        instance.Pleroma.Metadata.Features.Should().Contain("bubble_timeline");
    }

    [Fact]
    public async Task Get_DoesNotFallBack_OnOtherErrors() {
        handler.On(HttpMethod.Get, $"{Base}/api/v2/instance").WithStatus(HttpStatusCode.ServiceUnavailable);

        var act = () => Client().Instance.GetAsync();

        await act.Should().ThrowAsync<MastodonServerException>();
        handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task GetLegacy_ReadsTheV1DocumentAsItIs() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance").WithFixture("gotosocial/instance-v1.json");

        var legacy = await Client().Instance.GetLegacyAsync();

        AssertRequest("/api/v1/instance");
        legacy.Uri.Should().Be("gts.example.org");
        legacy.AccountDomain.Should().Be("example.org");
        legacy.ShortDescription.Should().Be("<p>A quiet server.</p>");
        legacy.Stats.UserCount.Should().Be(1);
        legacy.Stats.StatusCount.Should().Be(1830);
        legacy.Stats.DomainCount.Should().Be(210);
        legacy.Urls.StreamingApi.Should().Be("wss://gts.example.org");
        legacy.Registrations.Should().BeFalse();
        legacy.InvitesEnabled.Should().BeFalse();
        legacy.Configuration.Statuses.SupportedMimeTypes.Should().Equal("text/plain", "text/markdown");
    }

    [Fact]
    public async Task GetCustomEmojis_ReadsTheList() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/custom_emojis").WithFixture("mastodon/custom-emojis.json");

        var emojis = await Client().Instance.GetCustomEmojisAsync();

        AssertRequest("/api/v1/custom_emojis");
        emojis.Should().HaveCount(2);
        emojis[0].Shortcode.Should().Be("teapot");
        emojis[0].Category.Should().Be("Drinks");
        emojis[0].VisibleInPicker.Should().BeTrue();
        emojis[1].StaticUrl.Should().EndWith("/static/train_wave.png");
        emojis[1].Category.Should().BeNull();
    }

    [Fact]
    public async Task GetRules_ReadsTheRulesAndTheirTranslations() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/rules").WithFixture("mastodon/rules.json");

        var rules = await Client().Instance.GetRulesAsync();

        AssertRequest("/api/v1/instance/rules");
        rules.Should().HaveCount(2);
        rules[0].Id.Should().Be("1");
        rules[0].Translations.Should().HaveCount(2);
        rules[0].Translations["de"].Hint.Should().BeEmpty();
        rules[1].Hint.Should().BeEmpty();
        rules[1].Translations.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDomainBlocks_ReadsTheList_KeepingAnUnknownSeverity() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/domain_blocks").WithFixture("mastodon/domain-blocks.json");

        var blocks = await Client().Instance.GetDomainBlocksAsync();

        AssertRequest("/api/v1/instance/domain_blocks");
        blocks.Should().HaveCount(3);
        blocks[0].Domain.Should().Be("spam.example.net");
        blocks[0].Digest.Should().HaveLength(64);
        blocks[0].Severity.Should().Be(DomainBlockSeverity.Suspend);
        blocks[0].Comment.Should().Be("Spam");
        blocks[1].Severity.Should().Be(DomainBlockSeverity.Silence);
        blocks[1].Comment.Should().BeNull();
        blocks[2].Severity.Value.Should().Be("reject_media");
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, typeof(MastodonNotFoundException))]
    [InlineData(HttpStatusCode.Unauthorized, typeof(MastodonUnauthorizedException))]
    public async Task GetDomainBlocks_KeptPrivate_IsItsError(HttpStatusCode status, Type expected) {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/domain_blocks").WithStatus(status);

        var act = () => Client(token: null).Instance.GetDomainBlocksAsync();

        (await act.Should().ThrowAsync<MastodonApiException>()).Which.Should().BeOfType(expected);
    }

    [Fact]
    public async Task GetExtendedDescription_ReadsIt() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/extended_description")
            .WithFixture("mastodon/extended-description.json");

        var description = await Client().Instance.GetExtendedDescriptionAsync();

        AssertRequest("/api/v1/instance/extended_description");
        description.UpdatedAt.Should().Be(new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero));
        description.Content.Should().Be("<p>Run by volunteers since 2024.</p>");
    }

    [Fact]
    public async Task GetPrivacyPolicy_ReadsIt() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/privacy_policy").WithFixture("mastodon/privacy-policy.json");

        var policy = await Client().Instance.GetPrivacyPolicyAsync();

        AssertRequest("/api/v1/instance/privacy_policy");
        policy.UpdatedAt.Should().Be(new DateTimeOffset(2026, 9, 15, 0, 0, 0, TimeSpan.Zero));
        policy.Content.Should().Contain("as little as we can");
    }

    [Fact]
    public async Task GetTermsOfService_ReadsTheCurrentTerms() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/terms_of_service")
            .WithFixture("mastodon/terms-of-service.json");

        var terms = await Client().Instance.GetTermsOfServiceAsync();

        AssertRequest("/api/v1/instance/terms_of_service");
        terms.EffectiveDate.Should().Be(new DateOnly(2026, 7, 1));
        terms.Effective.Should().BeTrue();
        terms.Content.Should().Contain("Be kind");
        terms.SucceededBy.Should().Be(new DateOnly(2027, 1, 1));
    }

    [Fact]
    public async Task GetTermsOfService_ForADay_PutsItInThePath() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/terms_of_service/2027-01-01")
            .WithFixture("mastodon/terms-of-service.json");

        await Client().Instance.GetTermsOfServiceAsync(new DateOnly(2027, 1, 1));

        AssertRequest("/api/v1/instance/terms_of_service/2027-01-01");
    }

    [Fact]
    public async Task GetTermsOfService_WithoutTerms_IsNotFound() {
        var act = () => Client().Instance.GetTermsOfServiceAsync();

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/instance/terms_of_service");
    }

    [Fact]
    public async Task GetTranslationLanguages_ReadsEachSourceWithItsTargets() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/translation_languages")
            .WithFixture("mastodon/translation-languages.json");

        var languages = await Client().Instance.GetTranslationLanguagesAsync();

        AssertRequest("/api/v1/instance/translation_languages");
        languages.Should().HaveCount(2);
        languages[0].Source.Should().Be("en");
        languages[0].Targets.Should().Equal("de", "fr");
        languages[1].Source.Should().Be("und");
        languages[1].Targets.Should().Equal("en-GB", "de", "fr");
    }

    [Fact]
    public async Task GetTranslationLanguages_ReadsAnEmptyObject() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/translation_languages").WithBody("{}");

        var languages = await Client().Instance.GetTranslationLanguagesAsync();

        languages.Should().BeEmpty();
    }

    [Fact]
    public async Task GetLanguages_ReadsTheList() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/languages").WithFixture("mastodon/languages.json");

        var languages = await Client().Instance.GetLanguagesAsync();

        AssertRequest("/api/v1/instance/languages");
        languages.Should().HaveCount(2);
        languages[1].Code.Should().Be("fr");
        languages[1].Name.Should().Be("French");
    }

    [Fact]
    public async Task GetPeers_ReadsTheDomains() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/peers").WithFixture("mastodon/peers.json");

        var peers = await Client().Instance.GetPeersAsync();

        AssertRequest("/api/v1/instance/peers");
        peers.Should().Equal("example.org", "social.example.net", "gts.example.org");
    }

    [Fact]
    public async Task GetActivity_ReadsTheWeeks_FromStrings() {
        handler.On(HttpMethod.Get, $"{Base}/api/v1/instance/activity").WithFixture("mastodon/activity.json");

        var weeks = await Client().Instance.GetActivityAsync();

        AssertRequest("/api/v1/instance/activity");
        weeks.Should().HaveCount(2);
        weeks[0].Week.Should().Be(new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero));
        weeks[0].Statuses.Should().Be(4210);
        weeks[0].Logins.Should().Be(310);
        weeks[0].Registrations.Should().Be(12);
    }

    [Fact]
    public async Task GetOEmbed_SendsTheAddressAndSize() {
        handler.On(HttpMethod.Get, $"{Base}/api/oembed").WithFixture("mastodon/oembed.json");

        var preview = await Client().Instance.GetOEmbedAsync(
            "https://example.com/@alice/109302436954721999", maxWidth: 500, maxHeight: 300);

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/oembed");
        Uri.UnescapeDataString(request.Uri.Query)
            .Should().Be("?url=https://example.com/@alice/109302436954721999&maxwidth=500&maxheight=300");
        preview.Type.Should().Be("rich");
        preview.Version.Should().Be("1.0");
        preview.Title.Should().Be("New post by alice");
        preview.AuthorName.Should().Be("Alice");
        preview.AuthorUrl.Should().Be("https://example.com/@alice");
        preview.ProviderName.Should().Be("example.com");
        preview.ProviderUrl.Should().Be("https://example.com/");
        preview.CacheAge.Should().Be(86400);
        preview.Html.Should().StartWith("<iframe");
        preview.Width.Should().Be(400);
        preview.Height.Should().BeNull();
    }

    [Fact]
    public async Task GetOEmbed_LeavesOutTheSizeByDefault() {
        handler.On(HttpMethod.Get, $"{Base}/api/oembed").WithFixture("mastodon/oembed.json");

        await Client().Instance.GetOEmbedAsync("https://example.com/@alice/1");

        Uri.UnescapeDataString(handler.Requests.Single().Uri.Query).Should().Be("?url=https://example.com/@alice/1");
    }

    [Fact]
    public async Task IsHealthy_IsTrue_WhenTheServerAnswers200() {
        handler.On(HttpMethod.Get, $"{Base}/health").WithBody("OK");

        (await Client().Instance.IsHealthyAsync()).Should().BeTrue();
        AssertRequest("/health");
    }

    [Fact]
    public async Task IsHealthy_IsFalse_WhenTheServerAnswersAnError() {
        handler.On(HttpMethod.Get, $"{Base}/health").WithStatus(HttpStatusCode.ServiceUnavailable).WithBody("Not OK");

        (await Client().Instance.IsHealthyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task IsHealthy_Throws_WhenTheServerDoesNotAnswer() {
        handler.On(HttpMethod.Get, $"{Base}/health").Throws(new HttpRequestException("Connection refused"));

        var act = () => Client().Instance.IsHealthyAsync();

        await act.Should().ThrowAsync<MastodonConnectionException>();
    }

    [Fact]
    public async Task AnAnonymousClient_ReadsTheInstanceWithoutAToken() {
        handler.On(HttpMethod.Get, $"{Base}/api/v2/instance").WithFixture("mastodon/instance-v2.json");

        await Client(token: null).Instance.GetAsync();

        handler.Requests.Single().Header("Authorization").Should().BeNull();
    }

    private MastodonClient Client(string? token = "token") => handler.CreateMastodonClient(token);

    private void AssertRequest(string path) {
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be(path);
        request.Uri.Query.Should().BeEmpty();
    }
}
