using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class AnnualReportsApiTests {
    private const string ReportsUri = "https://social.example.com/api/v1/annual_reports";
    private const string YearUri = ReportsUri + "/2026";

    private readonly FakeHttpHandler handler = new();

    public static TheoryData<string> KnownStates => ["available", "generating", "eligible", "ineligible"];

    [Fact]
    public async Task GetAll_SendsAGet_AndReadsTheReports_WithTheirAccountsAndStatuses() {
        handler.On(HttpMethod.Get, ReportsUri).WithFixture("mastodon/annual-reports.json");

        var results = await handler.CreateMastodonClient().AnnualReports.GetAllAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ReportsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        results.Reports.Should().HaveCount(2);

        var report = results.Reports[0];
        report.Year.Should().Be(2026);
        report.AccountId.Should().Be("109302436954721982");
        report.SchemaVersion.Should().Be(2);
        report.ShareUrl.Should().Be("https://social.example.com/@alice/wrapstodon/2026/k3y");
        var data = report.Data!.Value;
        data.GetProperty("archetype").GetString().Should().Be("replier");
        data.GetProperty("time_series").GetArrayLength().Should().Be(2);
        data.GetProperty("top_hashtags")[0].GetProperty("name").GetString().Should().Be("trains");
        data.GetProperty("top_statuses").GetProperty("by_reblogs").GetString().Should().Be("113598300000000001");
        data.GetProperty("top_statuses").GetProperty("by_favourites").GetString().Should().Be("113598300000000001");

        results.Reports[1].ShareUrl.Should().BeNull();
        results.Reports[1].SchemaVersion.Should().Be(1);
        results.Accounts.Should().ContainSingle().Which.Username.Should().Be("alice");
        var status = results.Statuses.Should().ContainSingle().Which;
        status.ReblogsCount.Should().Be(48);
        status.FavoritesCount.Should().Be(131);
    }

    [Fact]
    public async Task GetAll_None_IsEmpty_AndAMissingDataIsNull() {
        handler.On(HttpMethod.Get, ReportsUri).WithBody(
            """{"annual_reports":[{"year":2026,"schema_version":2,"account_id":"1","data":null}],"accounts":null}""");

        var results = await handler.CreateMastodonClient().AnnualReports.GetAllAsync();

        results.Reports.Single().Data.Should().BeNull();
        results.Accounts.Should().BeEmpty();
        results.Statuses.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_AnEmptyAnswer_HasEmptyLists() {
        handler.On(HttpMethod.Get, ReportsUri).WithBody("{}");

        var results = await handler.CreateMastodonClient().AnnualReports.GetAllAsync();

        results.Reports.Should().BeEmpty();
        results.Accounts.Should().BeEmpty();
        results.Statuses.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_SendsTheYearInThePath() {
        handler.On(HttpMethod.Get, YearUri).WithFixture("mastodon/annual-reports.json");

        var results = await handler.CreateMastodonClient().AnnualReports.GetAsync(2026);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(YearUri);
        results.Reports[0].Year.Should().Be(2026);
    }

    [Fact]
    public async Task Get_AYearWithoutAReport_IsNotFound() {
        handler.On(HttpMethod.Get, ReportsUri + "/2019").WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().AnnualReports.GetAsync(2019);

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task GetState_SendsAGet_AndReadsTheState() {
        handler.On(HttpMethod.Get, YearUri + "/state").WithFixture("mastodon/annual-report-state.json");

        var state = await handler.CreateMastodonClient().AnnualReports.GetStateAsync(2026);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(YearUri + "/state");
        state.Should().Be(AnnualReportState.Available);
    }

    [Theory]
    [MemberData(nameof(KnownStates))]
    public async Task GetState_ReadsEveryKnownState(string value) {
        handler.On(HttpMethod.Get, YearUri + "/state").WithBody($$"""{"state":"{{value}}"}""");

        var state = await handler.CreateMastodonClient().AnnualReports.GetStateAsync(2026);

        state.Value.Should().Be(value);
        state.Should().BeOneOf(
            AnnualReportState.Available, AnnualReportState.Generating, AnnualReportState.Eligible,
            AnnualReportState.Ineligible);
    }

    [Fact]
    public async Task GetState_KeepsAStateTheLibraryDoesNotKnow() {
        handler.On(HttpMethod.Get, YearUri + "/state").WithBody("""{"state":"archived"}""");

        var state = await handler.CreateMastodonClient().AnnualReports.GetStateAsync(2026);

        state.Value.Should().Be("archived");
        state.ToString().Should().Be("archived");
        state.Should().NotBe(AnnualReportState.Available);
        state.Should().NotBe(AnnualReportState.Generating);
        state.Should().NotBe(AnnualReportState.Eligible);
        state.Should().NotBe(AnnualReportState.Ineligible);
    }

    [Fact]
    public async Task GetState_AnAnswerWithoutAState_IsAResponseError() {
        handler.On(HttpMethod.Get, YearUri + "/state").WithBody("{}");

        var act = () => handler.CreateMastodonClient().AnnualReports.GetStateAsync(2026);

        await act.Should().ThrowAsync<MastodonResponseException>();
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{}", true)]
    [InlineData(HttpStatusCode.OK, "", true)]
    [InlineData(HttpStatusCode.Accepted, "", false)]
    public async Task Generate_PostsWithoutABody_AndTellsAReportReadyFromOneBeingGenerated(
        HttpStatusCode status, string body, bool expected) {
        handler.On(HttpMethod.Post, YearUri + "/generate").WithStatus(status).WithBody(body);

        var ready = await handler.CreateMastodonClient().AnnualReports.GenerateAsync(2026);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(YearUri + "/generate");
        request.Body.Should().BeNull();
        ready.Should().Be(expected);
    }

    [Fact]
    public async Task MarkRead_PostsWithoutABody() {
        handler.On(HttpMethod.Post, YearUri + "/read").WithBody("{}");

        await handler.CreateMastodonClient().AnnualReports.MarkReadAsync(2026);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(YearUri + "/read");
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task MarkRead_AYearWithoutAReport_IsNotFound() {
        handler.On(HttpMethod.Post, ReportsUri + "/2019/read").WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().AnnualReports.MarkReadAsync(2019);

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AYearNotAboveZero_IsRefusedBeforeSending(int year) {
        var reports = handler.CreateMastodonClient().AnnualReports;

        (await FluentActions.Awaiting(() => reports.GetAsync(year))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("year");
        (await FluentActions.Awaiting(() => reports.GetStateAsync(year))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("year");
        (await FluentActions.Awaiting(() => reports.GenerateAsync(year))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("year");
        (await FluentActions.Awaiting(() => reports.MarkReadAsync(year))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("year");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public void TheData_RoundTripsUnchanged() {
        var fixture = Fixture.Read("mastodon/annual-reports.json");
        using var original = JsonDocument.Parse(fixture);
        var results = JsonSerializer.Deserialize(fixture, MastodonJsonContext.Default.AnnualReportsResults)!;

        var written = JsonSerializer.Serialize(results, MastodonJsonContext.Default.AnnualReportsResults);
        using var again = JsonDocument.Parse(written);

        var originalReports = original.RootElement.GetProperty("annual_reports");
        var writtenReports = again.RootElement.GetProperty("annual_reports");
        writtenReports.GetArrayLength().Should().Be(2);

        for (var index = 0; index < 2; index++) {
            JsonElement.DeepEquals(
                    originalReports[index].GetProperty("data"), writtenReports[index].GetProperty("data"))
                .Should().BeTrue();
        }
    }
}
