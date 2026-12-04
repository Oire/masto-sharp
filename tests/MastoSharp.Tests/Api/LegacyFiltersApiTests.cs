using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class LegacyFiltersApiTests {
    private const string FiltersUri = "https://social.example.com/api/v1/filters";
    private const string FilterUri = FiltersUri + "/1197";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetAll_ReadsMastodonsFilters() {
        handler.On(HttpMethod.Get, FiltersUri).WithFixture("mastodon/filters-v1.json");

        var filters = await handler.CreateMastodonClient().LegacyFilters.GetAllAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FiltersUri);
        request.Header("Authorization").Should().Be("Bearer token");
        filters.Should().HaveCount(2);

        var finale = filters[0];
        finale.Id.Should().Be("1197");
        finale.Phrase.Should().Be("season finale");
        finale.Context.Should().Equal(FilterContext.Home, FilterContext.Public, FilterContext.Thread);
        finale.ExpiresAt.Should().Be(new DateTimeOffset(2027, 1, 15, 9, 30, 0, TimeSpan.Zero));
        finale.Irreversible.Should().BeFalse();
        finale.WholeWord.Should().BeFalse();

        var tea = filters[1];
        tea.Context.Should().Equal(FilterContext.Notifications);
        tea.ExpiresAt.Should().BeNull();
        tea.Irreversible.Should().BeTrue();
        tea.WholeWord.Should().BeTrue();
    }

    [Fact]
    public async Task GetAll_ReadsPleromasFilters() {
        handler.On(HttpMethod.Get, FiltersUri).WithFixture("pleroma/filters-v1.json");

        var filters = await handler.CreateMastodonClient().LegacyFilters.GetAllAsync();

        filters.Select(filter => filter.Id).Should().Equal("1", "2");
        filters[0].Phrase.Should().Be("season finale");
        filters[0].WholeWord.Should().BeTrue();
        filters[0].ExpiresAt.Should().Be(new DateTimeOffset(2027, 1, 15, 9, 30, 0, TimeSpan.Zero));
        filters[1].Phrase.Should().Be("#spoilers");
        filters[1].Context.Should().Equal(
            FilterContext.Home, FilterContext.Notifications, FilterContext.Thread, FilterContext.Account);
        filters[1].Irreversible.Should().BeTrue();
        filters[1].ExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task Get_ReadsTheFilter_KeepingAContextTheLibraryDoesNotKnow() {
        handler.On(HttpMethod.Get, FilterUri)
            .WithBody("""{"id":"1197","phrase":"season finale","context":["home","bookmarks"]}""");

        var filter = await handler.CreateMastodonClient().LegacyFilters.GetAsync("1197");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FilterUri);
        filter.Phrase.Should().Be("season finale");
        filter.Context[1].Value.Should().Be("bookmarks");
        filter.ExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task Get_WithNullOrMissingMembers_ReadsEmptyOnes() {
        handler.On(HttpMethod.Get, FilterUri).WithBody("""{"id":"1197","phrase":null,"context":null}""");

        var filter = await handler.CreateMastodonClient().LegacyFilters.GetAsync("1197");

        filter.Phrase.Should().BeEmpty();
        filter.Context.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_OfAnUnknownFilter_IsNotFound() {
        handler.On(HttpMethod.Get, FiltersUri + "/1").WithStatus(HttpStatusCode.NotFound).WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().LegacyFilters.GetAsync("1");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task Create_PostsEverySetting_AsJson() {
        handler.On(HttpMethod.Post, FiltersUri)
            .WithBody("""{"id":"1200","phrase":"season finale","context":["home","thread"],"irreversible":true}""");
        var parameters = new LegacyFilterParameters {
            Phrase = "season finale",
            Context = [FilterContext.Home, FilterContext.Thread],
            Irreversible = true,
            WholeWord = false,
            ExpiresIn = TimeSpan.FromMinutes(30),
        };

        var filter = await handler.CreateMastodonClient().LegacyFilters.CreateAsync(parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(FiltersUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """
            {
              "phrase": "season finale",
              "context": ["home", "thread"],
              "irreversible": true,
              "whole_word": false,
              "expires_in": 1800
            }
            """);
        filter.Id.Should().Be("1200");
        filter.Irreversible.Should().BeTrue();
    }

    [Fact]
    public async Task Create_WithAPhraseAndContextAlone_LeavesTheSettingsOut() {
        handler.On(HttpMethod.Post, FiltersUri).WithBody("""{"id":"1200","phrase":"tea","context":["home"]}""");

        await handler.CreateMastodonClient().LegacyFilters.CreateAsync(
            new LegacyFilterParameters { Phrase = "tea", Context = [FilterContext.Home] });

        AssertJson(handler.Requests.Single().Body, """{"phrase":"tea","context":["home"]}""");
    }

    [Fact]
    public async Task Update_PutsThePhraseAndContexts_AndRemovesTheExpiry() {
        handler.On(HttpMethod.Put, FilterUri).WithBody("""{"id":"1197","phrase":"series finale","context":["home"]}""");
        var parameters = new LegacyFilterParameters {
            Phrase = "series finale",
            Context = [FilterContext.Home],
            ExpiresIn = Timeout.InfiniteTimeSpan,
        };

        var filter = await handler.CreateMastodonClient().LegacyFilters.UpdateAsync("1197", parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(FilterUri);
        AssertJson(request.Body, """{"phrase":"series finale","context":["home"],"expires_in":null}""");
        filter.Phrase.Should().Be("series finale");
    }

    [Fact]
    public async Task Update_OfAFilterWithSeveralKeywords_IsAValidationError() {
        handler.On(HttpMethod.Put, FilterUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-validation.json");

        var act = () => handler.CreateMastodonClient().LegacyFilters.UpdateAsync(
            "1197", new LegacyFilterParameters { Phrase = "tea", Context = [FilterContext.Public] });

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    public static TheoryData<LegacyFilterParameters> UnfitFilters => [
        new() { Phrase = "", Context = [FilterContext.Home] },
        new() { Phrase = "  ", Context = [FilterContext.Home] },
        new() { Phrase = null!, Context = [FilterContext.Home] },
        new() { Phrase = "tea", Context = [] },
        new() { Phrase = "tea", Context = null! },
        new() { Phrase = "tea", Context = [FilterContext.Home, default] },
        new() { Phrase = "tea", Context = [FilterContext.Home], ExpiresIn = TimeSpan.FromMilliseconds(500) },
    ];

    [Theory]
    [MemberData(nameof(UnfitFilters))]
    public async Task UnfitParameters_AreRefused_BeforeAnythingIsSent(LegacyFilterParameters parameters) {
        var client = handler.CreateMastodonClient();

        var create = () => client.LegacyFilters.CreateAsync(parameters);
        var update = () => client.LegacyFilters.UpdateAsync("1197", parameters);

        (await create.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await update.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task NullParameters_AreRefused() {
        var client = handler.CreateMastodonClient();

        var create = () => client.LegacyFilters.CreateAsync(null!);
        var update = () => client.LegacyFilters.UpdateAsync("1197", null!);

        await create.Should().ThrowAsync<ArgumentNullException>();
        await update.Should().ThrowAsync<ArgumentNullException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_SendsADelete_ToTheFilter() {
        handler.On(HttpMethod.Delete, FilterUri).WithBody("{}");

        await handler.CreateMastodonClient().LegacyFilters.DeleteAsync("1197");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(FilterUri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();
        var parameters = new LegacyFilterParameters { Phrase = "tea", Context = [FilterContext.Home] };

        Func<Task>[] calls = [
            () => client.LegacyFilters.GetAsync(string.Empty),
            () => client.LegacyFilters.UpdateAsync(string.Empty, parameters),
            () => client.LegacyFilters.DeleteAsync(string.Empty),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        }

        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
