using System.Globalization;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Admin;

public class AdminMetricsApiTests {
    private const string DimensionsUri = "https://social.example.com/api/v1/admin/dimensions";
    private const string MeasuresUri = "https://social.example.com/api/v1/admin/measures";
    private const string RetentionUri = "https://social.example.com/api/v1/admin/retention";

    private static readonly DateOnly November1 = new(2026, 11, 1);
    private static readonly DateOnly November30 = new(2026, 11, 30);

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetDimensions_PostsTheKeys_ThePeriod_TheLimit_AndWhatTheKeysNeed() {
        handler.On(HttpMethod.Post, DimensionsUri).WithFixture("mastodon/admin-dimensions.json");

        await handler.CreateMastodonClient().Admin.Metrics.GetDimensionsAsync(
            [
                AdminDimensionKey.Languages, AdminDimensionKey.TagServers, AdminDimensionKey.TagLanguages,
                AdminDimensionKey.InstanceAccounts, AdminDimensionKey.InstanceLanguages,
            ],
            November1, November30, new AdminDimensionParameters { Limit = 5, TagId = "411", Domain = "example.org" });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(DimensionsUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {"keys":["languages","tag_servers","tag_languages","instance_accounts","instance_languages"],
             "start_at":"2026-11-01","end_at":"2026-11-30","limit":5,
             "tag_servers":{"id":"411"},"tag_languages":{"id":"411"},
             "instance_accounts":{"domain":"example.org"},"instance_languages":{"domain":"example.org"}}
            """);
    }

    [Fact]
    public async Task GetDimensions_WithoutParameters_SendsOnlyTheKeysAndThePeriod_AndAnUnknownKeyAsGiven() {
        handler.On(HttpMethod.Post, DimensionsUri).WithBody("[]");

        var dimensions = await handler.CreateMastodonClient().Admin.Metrics.GetDimensionsAsync(
            [AdminDimensionKey.Sources, new AdminDimensionKey("moon_phases")], November1, November30);

        dimensions.Should().BeEmpty();
        AssertJson(
            handler.Requests.Single().Body,
            """{"keys":["sources","moon_phases"],"start_at":"2026-11-01","end_at":"2026-11-30"}""");
    }

    [Fact]
    public async Task GetDimensions_ReadsEachDimension() {
        handler.On(HttpMethod.Post, DimensionsUri).WithFixture("mastodon/admin-dimensions.json");

        var dimensions = await handler.CreateMastodonClient().Admin.Metrics.GetDimensionsAsync(
            [AdminDimensionKey.Languages], November1, November30);

        dimensions.Select(dimension => dimension.Key).Should().Equal(
            AdminDimensionKey.Languages, AdminDimensionKey.SpaceUsage, AdminDimensionKey.SoftwareVersions,
            AdminDimensionKey.TagServers);
        var english = dimensions[0].Data[0];
        english.Key.Should().Be("en");
        english.HumanKey.Should().Be("English");
        english.Value.Should().Be("1240");
        english.Unit.Should().BeNull();
        english.HumanValue.Should().BeNull();
        var database = dimensions[1].Data.Single();
        database.Value.Should().Be("2147483648");
        database.Unit.Should().Be("bytes");
        database.HumanValue.Should().Be("2 GB");
        dimensions[2].Data.Single().Value.Should().Be("5.0.0");
    }

    [Fact]
    public async Task GetMeasures_PostsTheKeys_ThePeriod_AndTheTagOrDomainUnderEachKeyThatNeedsIt() {
        handler.On(HttpMethod.Post, MeasuresUri).WithFixture("mastodon/admin-measures.json");

        await handler.CreateMastodonClient().Admin.Metrics.GetMeasuresAsync(
            [
                AdminMeasureKey.NewUsers, AdminMeasureKey.TagAccounts, AdminMeasureKey.TagUses,
                AdminMeasureKey.TagServers, AdminMeasureKey.InstanceAccounts,
                AdminMeasureKey.InstanceMediaAttachments, AdminMeasureKey.InstanceReports,
                AdminMeasureKey.InstanceStatuses, AdminMeasureKey.InstanceFollows, AdminMeasureKey.InstanceFollowers,
            ],
            November1, November30, new AdminMeasureParameters { TagId = "411", Domain = "example.org" });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(MeasuresUri);
        AssertJson(
            request.Body,
            """
            {"keys":["new_users","tag_accounts","tag_uses","tag_servers","instance_accounts",
                     "instance_media_attachments","instance_reports","instance_statuses","instance_follows",
                     "instance_followers"],
             "start_at":"2026-11-01","end_at":"2026-11-30",
             "tag_accounts":{"id":"411"},"tag_uses":{"id":"411"},"tag_servers":{"id":"411"},
             "instance_accounts":{"domain":"example.org"},"instance_media_attachments":{"domain":"example.org"},
             "instance_reports":{"domain":"example.org"},"instance_statuses":{"domain":"example.org"},
             "instance_follows":{"domain":"example.org"},"instance_followers":{"domain":"example.org"}}
            """);
    }

    [Fact]
    public async Task GetMeasures_SendsOnlyWhatTheKeysNeed_AndReadsEachMeasure() {
        handler.On(HttpMethod.Post, MeasuresUri).WithFixture("mastodon/admin-measures.json");

        var measures = await handler.CreateMastodonClient().Admin.Metrics.GetMeasuresAsync(
            [AdminMeasureKey.NewUsers, AdminMeasureKey.InstanceMediaAttachments], November1, November30,
            new AdminMeasureParameters { TagId = "411", Domain = "example.org" });

        AssertJson(
            handler.Requests.Single().Body,
            """
            {"keys":["new_users","instance_media_attachments"],"start_at":"2026-11-01","end_at":"2026-11-30",
             "instance_media_attachments":{"domain":"example.org"}}
            """);
        var users = measures[0];
        users.Key.Should().Be(AdminMeasureKey.NewUsers);
        users.Unit.Should().BeNull();
        users.Total.Should().Be(12);
        users.PreviousTotal.Should().Be(9);
        users.HumanValue.Should().BeNull();
        users.Data.Select(day => day.Value).Should().Equal(5, 7);
        users.Data[1].Date.Should().Be(new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));
        var media = measures[1];
        media.Key.Should().Be(AdminMeasureKey.InstanceMediaAttachments);
        media.Unit.Should().Be("bytes");
        media.Total.Should().Be(52428800);
        media.HumanValue.Should().Be("50 MB");
        media.PreviousTotal.Should().BeNull();
        media.Data[0].Date.Should().Be(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task GetRetention_PostsThePeriodAndTheFrequency_AndReadsEachCohort() {
        handler.On(HttpMethod.Post, RetentionUri).WithFixture("mastodon/admin-retention.json");
        var metrics = handler.CreateMastodonClient().Admin.Metrics;

        var cohorts = await metrics.GetRetentionAsync(November1, November30, AdminCohortFrequency.Month);
        await metrics.GetRetentionAsync(November1, November30);

        AssertJson(
            handler.Requests[0].Body, """{"start_at":"2026-11-01","end_at":"2026-11-30","frequency":"month"}""");
        AssertJson(handler.Requests[1].Body, """{"start_at":"2026-11-01","end_at":"2026-11-30"}""");
        handler.Requests[0].Uri.AbsoluteUri.Should().Be(RetentionUri);
        cohorts.Should().HaveCount(2);
        var first = cohorts[0];
        first.Period.Should().Be(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        first.Frequency.Should().Be(AdminCohortFrequency.Day);
        first.Data.Select(day => day.Rate).Should().Equal(1.0, 0.75);
        first.Data.Select(day => day.Value).Should().Equal(4, 3);
        first.Data[1].Date.Should().Be(new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));
        cohorts[1].Data.Single().Rate.Should().Be(0);
    }

    [Theory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    public async Task ThePeriod_IsSentInIso8601_WhateverTheCulture(string culture) {
        handler.On(HttpMethod.Post, RetentionUri).WithBody("[]");
        handler.On(HttpMethod.Post, MeasuresUri).WithBody("[]");
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);

        try {
            var metrics = handler.CreateMastodonClient().Admin.Metrics;
            await metrics.GetRetentionAsync(November1, November30);
            await metrics.GetMeasuresAsync([AdminMeasureKey.ActiveUsers], new DateOnly(2026, 2, 3), November30);
        } finally {
            CultureInfo.CurrentCulture = previous;
        }

        AssertJson(handler.Requests[0].Body, """{"start_at":"2026-11-01","end_at":"2026-11-30"}""");
        AssertJson(
            handler.Requests[1].Body, """{"keys":["active_users"],"start_at":"2026-02-03","end_at":"2026-11-30"}""");
    }

    [Fact]
    public async Task MissingKeys_OrAKeyWithoutWhatItNeeds_IsRefused_BeforeAnythingIsSent() {
        var metrics = handler.CreateMastodonClient().Admin.Metrics;

        (await FluentActions.Awaiting(() => metrics.GetDimensionsAsync(null!, November1, November30))
            .Should().ThrowAsync<ArgumentNullException>()).WithParameterName("keys");
        (await FluentActions.Awaiting(() => metrics.GetDimensionsAsync([], November1, November30))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("keys");
        (await FluentActions.Awaiting(() => metrics.GetMeasuresAsync([default], November1, November30))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("keys");
        (await FluentActions.Awaiting(
                () => metrics.GetDimensionsAsync([AdminDimensionKey.TagLanguages], November1, November30))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await FluentActions.Awaiting(
                () => metrics.GetDimensionsAsync(
                    [AdminDimensionKey.InstanceAccounts], November1, November30,
                    new AdminDimensionParameters { TagId = "411" }))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await FluentActions.Awaiting(
                () => metrics.GetMeasuresAsync(
                    [AdminMeasureKey.TagUses], November1, November30, new AdminMeasureParameters { Domain = "x.org" }))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await FluentActions.Awaiting(
                () => metrics.GetMeasuresAsync([AdminMeasureKey.InstanceFollowers], November1, November30))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
