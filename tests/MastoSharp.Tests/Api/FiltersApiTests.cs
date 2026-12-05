using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class FiltersApiTests {
    private const string FiltersUri = "https://social.example.com/api/v2/filters";
    private const string FilterUri = FiltersUri + "/19972";
    private const string KeywordUri = FiltersUri + "/keywords/1197";
    private const string StatusUri = FiltersUri + "/statuses/301";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetAll_ReadsTheFilters_WithTheirKeywordsAndStatuses() {
        handler.On(HttpMethod.Get, FiltersUri).WithFixture("mastodon/filters.json");

        var filters = await handler.CreateMastodonClient().Filters.GetAllAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FiltersUri);
        request.Header("Authorization").Should().Be("Bearer token");
        filters.Select(filter => filter.Title).Should().Equal("Railway spoilers", "Tea debates");

        var spoilers = filters[0];
        spoilers.Id.Should().Be("19972");
        spoilers.Context.Should().Equal(FilterContext.Home, FilterContext.Public, FilterContext.Thread);
        spoilers.ExpiresAt.Should().Be(new DateTimeOffset(2027, 1, 15, 9, 30, 0, TimeSpan.Zero));
        spoilers.FilterAction.Should().Be(FilterAction.Warn);
        spoilers.Keywords.Select(keyword => (keyword.Id, keyword.Keyword, keyword.WholeWord))
            .Should().Equal(("1197", "season finale", false), ("1198", "timetable leak", true));
        spoilers.Statuses.Should().ContainSingle()
            .Which.Should().Be(new FilterStatus { Id = "301", StatusId = "113598300000000050" });

        var tea = filters[1];
        tea.Context.Should().Equal(FilterContext.Notifications, FilterContext.Account);
        tea.ExpiresAt.Should().BeNull();
        tea.FilterAction.Should().Be(FilterAction.Blur);
        tea.Statuses.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_WithNoFilter_IsEmpty() {
        handler.On(HttpMethod.Get, FiltersUri).WithBody("[]");

        var filters = await handler.CreateMastodonClient().Filters.GetAllAsync();

        filters.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_ReadsTheFilter() {
        handler.On(HttpMethod.Get, FilterUri).WithFixture("mastodon/filter.json");

        var filter = await handler.CreateMastodonClient().Filters.GetAsync("19972");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FilterUri);
        filter.Title.Should().Be("Railway spoilers");
        filter.FilterAction.Should().Be(FilterAction.Hide);
        filter.Keywords.Should().ContainSingle().Which.Keyword.Should().Be("season finale");
    }

    [Fact]
    public async Task Get_KeepsAFilterActionAndContextTheLibraryDoesNotKnow() {
        handler.On(HttpMethod.Get, FilterUri).WithBody(
            """{"id":"19972","title":"Later","context":["home","bookmarks"],"filter_action":"collapse"}""");

        var filter = await handler.CreateMastodonClient().Filters.GetAsync("19972");

        filter.FilterAction.Value.Should().Be("collapse");
        filter.FilterAction.Should().NotBe(FilterAction.Warn);
        filter.FilterAction.Should().NotBe(FilterAction.Hide);
        filter.FilterAction.Should().NotBe(FilterAction.Blur);
        filter.Context[1].Value.Should().Be("bookmarks");
        filter.Keywords.Should().BeEmpty();
        filter.Statuses.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_OfAnUnknownFilter_IsNotFound() {
        handler.On(HttpMethod.Get, FiltersUri + "/1").WithStatus(HttpStatusCode.NotFound).WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Filters.GetAsync("1");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task Create_PostsEverySetting_AndTheKeywords_AsJson() {
        handler.On(HttpMethod.Post, FiltersUri).WithFixture("mastodon/filter.json");
        var parameters = new FilterParameters {
            Title = "Railway spoilers",
            Context = [FilterContext.Home, FilterContext.Public, FilterContext.Thread],
            Action = FilterAction.Hide,
            ExpiresIn = TimeSpan.FromDays(1) + TimeSpan.FromMilliseconds(600),
            Keywords = [
                new FilterKeywordParameters { Keyword = "season finale", WholeWord = false },
                new FilterKeywordParameters { Keyword = "timetable leak" },
            ],
        };

        var filter = await handler.CreateMastodonClient().Filters.CreateAsync(parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(FiltersUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """
            {
              "title": "Railway spoilers",
              "context": ["home", "public", "thread"],
              "filter_action": "hide",
              "expires_in": 86400,
              "keywords_attributes": [
                {"keyword": "season finale", "whole_word": false},
                {"keyword": "timetable leak"}
              ]
            }
            """);
        filter.Id.Should().Be("19972");
    }

    [Fact]
    public async Task Create_WithATitleAndContextAlone_LeavesTheSettingsOut() {
        handler.On(HttpMethod.Post, FiltersUri).WithFixture("mastodon/filter.json");

        await handler.CreateMastodonClient().Filters.CreateAsync(
            new FilterParameters { Title = "Railway spoilers", Context = [FilterContext.Home] });

        AssertJson(handler.Requests.Single().Body, """{"title":"Railway spoilers","context":["home"]}""");
    }

    [Fact]
    public async Task Create_SendsABlurAction_AndAnActionTheLibraryDoesNotKnow_AsGiven() {
        handler.On(HttpMethod.Post, FiltersUri).WithFixture("mastodon/filter.json");
        var client = handler.CreateMastodonClient();

        await client.Filters.CreateAsync(
            new FilterParameters { Title = "Tea", Context = [FilterContext.Home], Action = FilterAction.Blur });
        await client.Filters.CreateAsync(
            new FilterParameters { Title = "Tea", Context = [FilterContext.Home], Action = new FilterAction("collapse") });
        await client.Filters.CreateAsync(
            new FilterParameters { Title = "Tea", Context = [FilterContext.Home], Action = default(FilterAction) });

        AssertJson(handler.Requests[0].Body, """{"title":"Tea","context":["home"],"filter_action":"blur"}""");
        AssertJson(handler.Requests[1].Body, """{"title":"Tea","context":["home"],"filter_action":"collapse"}""");
        AssertJson(handler.Requests[2].Body, """{"title":"Tea","context":["home"]}""");
    }

    [Fact]
    public async Task Create_WithNoExpiry_SendsANullExpiry() {
        handler.On(HttpMethod.Post, FiltersUri).WithFixture("mastodon/filter.json");

        await handler.CreateMastodonClient().Filters.CreateAsync(new FilterParameters {
            Title = "Tea",
            Context = [FilterContext.Home],
            ExpiresIn = Timeout.InfiniteTimeSpan,
        });

        AssertJson(handler.Requests.Single().Body, """{"title":"Tea","context":["home"],"expires_in":null}""");
    }

    [Fact]
    public async Task Create_RefusedByTheServer_IsAValidationError() {
        handler.On(HttpMethod.Post, FiltersUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-validation.json");

        var act = () => handler.CreateMastodonClient().Filters.CreateAsync(
            new FilterParameters { Title = "Tea", Context = [FilterContext.Home] });

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    public static TheoryData<FilterParameters> UnfitNewFilters => [
        new() { Context = [FilterContext.Home] },
        new() { Title = "  ", Context = [FilterContext.Home] },
        new() { Title = "Tea" },
        new() { Title = "Tea", Context = [] },
        new() { Title = "Tea", Context = [default] },
        new() { Title = "Tea", Context = [FilterContext.Home], Keywords = [null!] },
        new() { Title = "Tea", Context = [FilterContext.Home], Keywords = [new() { Keyword = " " }] },
        new() { Title = "Tea", Context = [FilterContext.Home], Keywords = [new() { Id = "1197", Keyword = "tea" }] },
        new() { Title = "Tea", Context = [FilterContext.Home], Keywords = [new() { Keyword = "tea", Destroy = true }] },
        new() { Title = "Tea", Context = [FilterContext.Home], ExpiresIn = TimeSpan.FromMilliseconds(999) },
        new() { Title = "Tea", Context = [FilterContext.Home], ExpiresIn = TimeSpan.FromSeconds(-5) },
    ];

    [Theory]
    [MemberData(nameof(UnfitNewFilters))]
    public async Task Create_WithUnfitParameters_IsRefused_BeforeAnythingIsSent(FilterParameters parameters) {
        var act = () => handler.CreateMastodonClient().Filters.CreateAsync(parameters);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_PutsOnlyWhatChanges_WithKeywordsAddedChangedAndDestroyed() {
        handler.On(HttpMethod.Put, FilterUri).WithFixture("mastodon/filter.json");
        var parameters = new FilterParameters {
            Title = "Railway spoilers",
            Keywords = [
                new FilterKeywordParameters { Keyword = "platform change", WholeWord = true },
                new FilterKeywordParameters { Id = "1197", Keyword = "season finale", WholeWord = true },
                new FilterKeywordParameters { Id = "1198", Keyword = "ignored when destroyed", Destroy = true },
            ],
        };

        var filter = await handler.CreateMastodonClient().Filters.UpdateAsync("19972", parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(FilterUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """
            {
              "title": "Railway spoilers",
              "keywords_attributes": [
                {"keyword": "platform change", "whole_word": true},
                {"id": "1197", "keyword": "season finale", "whole_word": true},
                {"id": "1198", "_destroy": true}
              ]
            }
            """);
        filter.Id.Should().Be("19972");
    }

    [Fact]
    public async Task Update_WithAnInfiniteExpiry_RemovesTheExpiry() {
        handler.On(HttpMethod.Put, FilterUri).WithFixture("mastodon/filter.json");

        await handler.CreateMastodonClient().Filters.UpdateAsync(
            "19972", new FilterParameters { ExpiresIn = Timeout.InfiniteTimeSpan });

        AssertJson(handler.Requests.Single().Body, """{"expires_in":null}""");
    }

    [Fact]
    public async Task Update_SendsTheContextsAndAction() {
        handler.On(HttpMethod.Put, FilterUri).WithFixture("mastodon/filter.json");

        await handler.CreateMastodonClient().Filters.UpdateAsync("19972", new FilterParameters {
            Context = [FilterContext.Thread],
            Action = FilterAction.Warn,
            ExpiresIn = TimeSpan.FromHours(6),
        });

        AssertJson(
            handler.Requests.Single().Body, """{"context":["thread"],"filter_action":"warn","expires_in":21600}""");
    }

    public static TheoryData<FilterParameters> UnfitChanges => [
        new(),
        new() { Action = default(FilterAction) },
        new() { Keywords = [] },
        new() { Title = "" },
        new() { Context = [] },
        new() { Context = [FilterContext.Home, default] },
        new() { Keywords = [new() { Destroy = true }] },
        new() { Keywords = [new() { WholeWord = true }] },
        new() { Keywords = [new() { Id = "", Destroy = true }] },
        new() { Keywords = [new() { Id = "1197", Keyword = "" }] },
        new() { ExpiresIn = TimeSpan.Zero },
    ];

    [Theory]
    [MemberData(nameof(UnfitChanges))]
    public async Task Update_WithUnfitParameters_IsRefused_BeforeAnythingIsSent(FilterParameters parameters) {
        var act = () => handler.CreateMastodonClient().Filters.UpdateAsync("19972", parameters);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task NullParameters_AreRefused() {
        var client = handler.CreateMastodonClient();

        var create = () => client.Filters.CreateAsync(null!);
        var update = () => client.Filters.UpdateAsync("19972", null!);

        await create.Should().ThrowAsync<ArgumentNullException>();
        await update.Should().ThrowAsync<ArgumentNullException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_SendsADelete_ToTheFilter() {
        handler.On(HttpMethod.Delete, FilterUri).WithBody("{}");

        await handler.CreateMastodonClient().Filters.DeleteAsync("19972");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(FilterUri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task GetKeywords_ReadsTheFiltersKeywords() {
        handler.On(HttpMethod.Get, FilterUri + "/keywords").WithFixture("mastodon/filter-keywords.json");

        var keywords = await handler.CreateMastodonClient().Filters.GetKeywordsAsync("19972");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FilterUri + "/keywords");
        keywords.Select(keyword => (keyword.Id, keyword.Keyword, keyword.WholeWord))
            .Should().Equal(("1197", "season finale", false), ("1198", "timetable leak", true));
    }

    [Fact]
    public async Task AddKeyword_PostsTheKeyword_ToTheFilter() {
        handler.On(HttpMethod.Post, FilterUri + "/keywords")
            .WithBody("""{"id":"1200","keyword":"platform change","whole_word":true}""");

        var keyword = await handler.CreateMastodonClient().Filters.AddKeywordAsync("19972", "platform change", true);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(FilterUri + "/keywords");
        AssertJson(request.Body, """{"keyword":"platform change","whole_word":true}""");
        keyword.Should().Be(new FilterKeyword { Id = "1200", Keyword = "platform change", WholeWord = true });
    }

    [Fact]
    public async Task AddKeyword_WithoutWholeWord_LeavesItToTheServer() {
        handler.On(HttpMethod.Post, FilterUri + "/keywords")
            .WithBody("""{"id":"1200","keyword":"platform change","whole_word":true}""");

        await handler.CreateMastodonClient().Filters.AddKeywordAsync("19972", "platform change");

        AssertJson(handler.Requests.Single().Body, """{"keyword":"platform change"}""");
    }

    [Fact]
    public async Task GetKeyword_ReadsTheKeyword() {
        handler.On(HttpMethod.Get, KeywordUri).WithBody("""{"id":"1197","keyword":"season finale","whole_word":false}""");

        var keyword = await handler.CreateMastodonClient().Filters.GetKeywordAsync("1197");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(KeywordUri);
        keyword.Keyword.Should().Be("season finale");
        keyword.WholeWord.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateKeyword_PutsTheKeyword() {
        handler.On(HttpMethod.Put, KeywordUri).WithBody("""{"id":"1197","keyword":"series finale","whole_word":false}""");

        var keyword = await handler.CreateMastodonClient().Filters.UpdateKeywordAsync("1197", "series finale", false);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(KeywordUri);
        AssertJson(request.Body, """{"keyword":"series finale","whole_word":false}""");
        keyword.Keyword.Should().Be("series finale");
    }

    [Fact]
    public async Task DeleteKeyword_SendsADelete_ToTheKeyword() {
        handler.On(HttpMethod.Delete, KeywordUri).WithBody("{}");

        await handler.CreateMastodonClient().Filters.DeleteKeywordAsync("1197");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(KeywordUri);
        request.Body.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyKeyword_IsRefused_BeforeAnythingIsSent(string keyword) {
        var client = handler.CreateMastodonClient();

        var add = () => client.Filters.AddKeywordAsync("19972", keyword);
        var update = () => client.Filters.UpdateKeywordAsync("1197", keyword);
        var none = () => client.Filters.AddKeywordAsync("19972", null!);

        (await add.Should().ThrowAsync<ArgumentException>()).WithParameterName("keyword");
        (await update.Should().ThrowAsync<ArgumentException>()).WithParameterName("keyword");
        (await none.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("keyword");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetStatuses_ReadsTheFiltersStatuses() {
        handler.On(HttpMethod.Get, FilterUri + "/statuses").WithFixture("mastodon/filter-statuses.json");

        var statuses = await handler.CreateMastodonClient().Filters.GetStatusesAsync("19972");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FilterUri + "/statuses");
        statuses.Select(status => (status.Id, status.StatusId))
            .Should().Equal(("301", "113598300000000050"), ("302", "113598300000000051"));
    }

    [Fact]
    public async Task AddStatus_PostsTheStatusId_ToTheFilter() {
        handler.On(HttpMethod.Post, FilterUri + "/statuses")
            .WithBody("""{"id":"303","status_id":"113598300000000052"}""");

        var entry = await handler.CreateMastodonClient().Filters.AddStatusAsync("19972", "113598300000000052");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(FilterUri + "/statuses");
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"status_id":"113598300000000052"}""");
        entry.Should().Be(new FilterStatus { Id = "303", StatusId = "113598300000000052" });
    }

    [Fact]
    public async Task GetStatus_ReadsTheEntry() {
        handler.On(HttpMethod.Get, StatusUri).WithBody("""{"id":"301","status_id":"113598300000000050"}""");

        var entry = await handler.CreateMastodonClient().Filters.GetStatusAsync("301");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(StatusUri);
        entry.StatusId.Should().Be("113598300000000050");
    }

    [Fact]
    public async Task DeleteStatus_SendsADelete_ToTheEntry() {
        handler.On(HttpMethod.Delete, StatusUri).WithBody("{}");

        await handler.CreateMastodonClient().Filters.DeleteStatusAsync("301");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(StatusUri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task AnId_IsEscapedInThePath() {
        handler.On(HttpMethod.Get, FiltersUri + "/keywords/a%2Fb").WithBody("""{"id":"a/b","keyword":"tea"}""");

        await handler.CreateMastodonClient().Filters.GetKeywordAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(FiltersUri + "/keywords/a%2Fb");
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_WithItsParameterName_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();
        var change = new FilterParameters { Title = "Tea" };

        (string Name, Func<Task> Call)[] calls = [
            ("id", () => client.Filters.GetAsync(string.Empty)),
            ("id", () => client.Filters.UpdateAsync(string.Empty, change)),
            ("id", () => client.Filters.DeleteAsync(string.Empty)),
            ("filterId", () => client.Filters.GetKeywordsAsync(string.Empty)),
            ("filterId", () => client.Filters.AddKeywordAsync(string.Empty, "tea")),
            ("id", () => client.Filters.GetKeywordAsync(string.Empty)),
            ("id", () => client.Filters.UpdateKeywordAsync(string.Empty, "tea")),
            ("id", () => client.Filters.DeleteKeywordAsync(string.Empty)),
            ("filterId", () => client.Filters.GetStatusesAsync(string.Empty)),
            ("filterId", () => client.Filters.AddStatusAsync(string.Empty, "1")),
            ("statusId", () => client.Filters.AddStatusAsync("19972", string.Empty)),
            ("id", () => client.Filters.GetStatusAsync(string.Empty)),
            ("id", () => client.Filters.DeleteStatusAsync(string.Empty)),
        ];

        foreach (var (name, call) in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName(name);
        }

        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
