using System.Net;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class DiscoveryApisTests {
    private const string Base = "https://social.example.com/api";
    private const string SearchUri = Base + "/v2/search";
    private const string TrendsUri = Base + "/v1/trends";
    private const string DirectoryUri = Base + "/v1/directory";
    private const string SuggestionsUri = Base + "/v2/suggestions";
    private const string LegacySuggestionsUri = Base + "/v1/suggestions";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Search_WithoutParameters_SendsTheQueryAlone_AndReadsTheThreeKinds() {
        handler.On(HttpMethod.Get, SearchUri).WithFixture("mastodon/search.json");

        var results = await handler.CreateMastodonClient().Search.SearchAsync("night trains");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v2/search");
        request.Uri.Query.Should().Be("?q=night%20trains");
        request.Header("Authorization").Should().Be("Bearer token");
        request.Body.Should().BeNull();
        results.Accounts.Should().ContainSingle().Which.Acct.Should().Be("bob@example.org");
        var status = results.Statuses.Should().ContainSingle().Subject;
        status.Id.Should().Be("113597900000000010");
        status.Account.Username.Should().Be("bob");
        status.Content.Should().Contain("night train");
        var hashtag = results.Hashtags.Should().ContainSingle().Subject;
        hashtag.Name.Should().Be("nighttrains");
        hashtag.History.Should().ContainSingle().Which.Uses.Should().Be(8);
        hashtag.Following.Should().BeFalse();
    }

    [Fact]
    public async Task Search_SendsEveryParameter() {
        handler.On(HttpMethod.Get, SearchUri).WithFixture("mastodon/search.json");
        var parameters = new SearchParameters {
            Type = SearchType.Statuses,
            Resolve = true,
            Following = true,
            AccountId = "109302436954721990",
            ExcludeUnreviewed = true,
            MaxId = "113597900000000099",
            MinId = "113597900000000001",
            Limit = 5,
            Offset = 10,
        };

        await handler.CreateMastodonClient().Search.SearchAsync("from:bob", parameters);

        handler.Requests.Single().Uri.Query.Should().Be(
            "?q=from%3Abob&type=statuses&resolve=true&following=true&account_id=109302436954721990"
            + "&exclude_unreviewed=true&max_id=113597900000000099&min_id=113597900000000001&limit=5&offset=10");
    }

    [Theory]
    [InlineData(SearchType.Accounts, "accounts")]
    [InlineData(SearchType.Hashtags, "hashtags")]
    [InlineData(SearchType.Statuses, "statuses")]
    public async Task Search_SendsEachTypeByItsWireName(SearchType type, string wireName) {
        handler.On(HttpMethod.Get, SearchUri).WithBody("{}");

        await handler.CreateMastodonClient().Search.SearchAsync("tea", new SearchParameters { Type = type });

        handler.Requests.Single().Uri.Query.Should().Be($"?q=tea&type={wireName}");
    }

    [Fact]
    public async Task Search_FalseFlags_AreNotSent() {
        handler.On(HttpMethod.Get, SearchUri).WithBody("{}");

        await handler.CreateMastodonClient().Search.SearchAsync(
            "tea", new SearchParameters { Resolve = false, Following = false, ExcludeUnreviewed = false });

        handler.Requests.Single().Uri.Query.Should().Be("?q=tea");
    }

    [Fact]
    public async Task Search_PagesByOffset() {
        handler.On(HttpMethod.Get, SearchUri).WithBody("""{"accounts":[],"statuses":[],"hashtags":[]}""");
        var search = handler.CreateMastodonClient().Search;
        var first = new SearchParameters { Type = SearchType.Accounts, Limit = 20 };

        await search.SearchAsync("bob", first);
        await search.SearchAsync("bob", first with { Offset = 20 });

        handler.Requests.Select(request => request.Uri.Query).Should().Equal(
            "?q=bob&type=accounts&limit=20",
            "?q=bob&type=accounts&limit=20&offset=20");
    }

    [Fact]
    public async Task Search_KindsTheServerLeftOutOrSentAsNull_ReadAsEmpty() {
        handler.On(HttpMethod.Get, SearchUri).WithBody("""{"accounts":[],"statuses":null}""");

        var results = await handler.CreateMastodonClient().Search.SearchAsync(
            "tea", new SearchParameters { Type = SearchType.Accounts });

        results.Accounts.Should().BeEmpty();
        results.Statuses.Should().BeEmpty();
        results.Hashtags.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Search_AnEmptyQuery_IsRefused_BeforeSending(string query) {
        var act = () => handler.CreateMastodonClient().Search.SearchAsync(query);

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("query");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_ANullQuery_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Search.SearchAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).Which.ParamName.Should().Be("query");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_ResolvingWithoutAToken_IsUnauthorized() {
        handler.On(HttpMethod.Get, SearchUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"Search queries that resolve remote resources are not supported without authentication"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Search.SearchAsync(
            "bob@example.org", new SearchParameters { Resolve = true });

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
        handler.Requests.Single().Header("Authorization").Should().BeNull();
    }

    [Fact]
    public async Task Search_AnEmptyQueryTheServerRefuses_IsABadRequest() {
        handler.On(HttpMethod.Get, SearchUri)
            .WithStatus(HttpStatusCode.BadRequest)
            .WithBody("""{"error":"Search query is too short"}""");

        var act = () => handler.CreateMastodonClient().Search.SearchAsync("#");

        await act.Should().ThrowAsync<MastodonBadRequestException>();
    }

    [Fact]
    public async Task TrendingTags_WithoutLimitOrOffset_SendNoQuery_AndReadTheTags() {
        handler.On(HttpMethod.Get, TrendsUri + "/tags").WithFixture("mastodon/trends-tags.json");

        var tags = await handler.CreateMastodonClient(accessToken: null).Trends.GetTagsAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(TrendsUri + "/tags");
        request.Header("Authorization").Should().BeNull();
        tags.Select(tag => tag.Name).Should().Equal("nighttrains", "café");
        tags[0].History.Should().HaveCount(2);
        tags[0].History[0].Uses.Should().Be(48);
        tags[0].History[0].Accounts.Should().Be(31);
        tags[0].Following.Should().BeTrue();
    }

    [Fact]
    public async Task TrendingTags_PageByOffset() {
        handler.On(HttpMethod.Get, TrendsUri + "/tags").WithFixture("mastodon/trends-tags.json");
        var trends = handler.CreateMastodonClient().Trends;

        await trends.GetTagsAsync(limit: 10);
        await trends.GetTagsAsync(limit: 10, offset: 10);

        handler.Requests.Select(request => request.Uri.Query).Should().Equal("?limit=10", "?limit=10&offset=10");
    }

    [Fact]
    public async Task TrendingStatuses_SendTheirPathAndOffset_AndReadTheStatuses() {
        handler.On(HttpMethod.Get, TrendsUri + "/statuses").WithFixture("mastodon/trends-statuses.json");

        var statuses = await handler.CreateMastodonClient().Trends.GetStatusesAsync(limit: 20, offset: 40);

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/trends/statuses");
        request.Uri.Query.Should().Be("?limit=20&offset=40");
        statuses.Select(status => status.Id).Should().Equal("113597900000000010", "113597950000000020");
        statuses[1].Account.Username.Should().Be("alice");
        statuses[1].ReblogsCount.Should().Be(40);
    }

    [Fact]
    public async Task TrendingLinks_SendTheirPath_AndReadTheCardAndItsHistory() {
        handler.On(HttpMethod.Get, TrendsUri + "/links").WithFixture("mastodon/trends-links.json");

        var links = await handler.CreateMastodonClient().Trends.GetLinksAsync(offset: 5);

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/trends/links");
        request.Uri.Query.Should().Be("?offset=5");
        var link = links.Should().ContainSingle().Subject;
        link.Should().BeAssignableTo<PreviewCard>();
        link.Url.Should().Be("https://news.example.org/trains");
        link.Title.Should().Be("Night trains are back");
        link.Type.Should().Be(PreviewCardType.Link);
        link.ProviderName.Should().Be("Example News");
        link.Authors.Should().ContainSingle().Which.Name.Should().Be("Bob Example");
        link.Width.Should().Be(400);
        link.PublishedAt.Should().Be(new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero));
        link.History.Should().HaveCount(2);
        link.History[0].Day.Should().Be(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        link.History[0].Uses.Should().Be(96);
        link.History[0].Accounts.Should().Be(80);
        link.History[1].Uses.Should().Be(3);
    }

    [Fact]
    public async Task ATrendingLinkWithoutHistory_ReadsAnEmptyHistory() {
        handler.On(HttpMethod.Get, TrendsUri + "/links").WithBody(
            """[{"url":"https://news.example.org/tea","title":"Tea","type":"link","history":null}]""");

        var links = await handler.CreateMastodonClient().Trends.GetLinksAsync();

        links.Should().ContainSingle().Which.History.Should().BeEmpty();
    }

    [Fact]
    public async Task Directory_WithoutParameters_SendsNoQuery_AndReadsTheAccounts() {
        handler.On(HttpMethod.Get, DirectoryUri).WithFixture("mastodon/directory.json");

        var accounts = await handler.CreateMastodonClient(accessToken: null).Directory.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(DirectoryUri);
        request.Header("Authorization").Should().BeNull();
        accounts.Select(account => account.Username).Should().Equal("alice", "dave");
    }

    [Fact]
    public async Task Directory_SendsEveryParameter() {
        handler.On(HttpMethod.Get, DirectoryUri).WithFixture("mastodon/directory.json");

        await handler.CreateMastodonClient().Directory.GetAsync(
            new DirectoryParameters { Order = DirectoryOrder.New, Local = true, Limit = 40, Offset = 80 });

        handler.Requests.Single().Uri.Query.Should().Be("?order=new&local=true&limit=40&offset=80");
    }

    [Theory]
    [InlineData(DirectoryOrder.Active, "active")]
    [InlineData(DirectoryOrder.New, "new")]
    public async Task Directory_SendsEachOrderByItsWireName(DirectoryOrder order, string wireName) {
        handler.On(HttpMethod.Get, DirectoryUri).WithBody("[]");

        await handler.CreateMastodonClient().Directory.GetAsync(new DirectoryParameters { Order = order });

        handler.Requests.Single().Uri.Query.Should().Be($"?order={wireName}");
    }

    [Fact]
    public async Task Directory_PagesByOffset_AndALocalFalseIsNotSent() {
        handler.On(HttpMethod.Get, DirectoryUri).WithBody("[]");
        var directory = handler.CreateMastodonClient().Directory;
        var first = new DirectoryParameters { Local = false, Limit = 40 };

        await directory.GetAsync(first);
        await directory.GetAsync(first with { Offset = 40 });

        handler.Requests.Select(request => request.Uri.Query).Should().Equal("?limit=40", "?limit=40&offset=40");
    }

    [Fact]
    public async Task Suggestions_SendTheLimit_AndReadTheSourcesAsOpenValues() {
        handler.On(HttpMethod.Get, SuggestionsUri).WithFixture("mastodon/suggestions.json");

        var suggestions = await handler.CreateMastodonClient().Suggestions.GetAsync(limit: 10);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v2/suggestions");
        request.Uri.Query.Should().Be("?limit=10");
        request.Header("Authorization").Should().Be("Bearer token");
        suggestions.Should().HaveCount(2);
        suggestions[0].Account.Username.Should().Be("dave");
        suggestions[0].Source.Should().Be(AccountSuggestionSource.Global);
        suggestions[0].Sources.Should().Equal(AccountSuggestionSource.Featured, AccountSuggestionSource.MostFollowed);
        suggestions[1].Account.Acct.Should().Be("bob@example.org");
        suggestions[1].Source.Should().Be(AccountSuggestionSource.PastInteractions);
        suggestions[1].Sources[0].Should().Be(AccountSuggestionSource.FriendsOfFriends);
        suggestions[1].Sources[1].Value.Should().Be("similar_to_lately_read");
        suggestions[1].Sources[1].Should().NotBe(AccountSuggestionSource.SimilarToRecentlyFollowed);
    }

    [Fact]
    public async Task Suggestions_WithoutALimit_SendNoQuery() {
        handler.On(HttpMethod.Get, SuggestionsUri).WithBody("[]");

        var suggestions = await handler.CreateMastodonClient().Suggestions.GetAsync();

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(SuggestionsUri);
        suggestions.Should().BeEmpty();
    }

    [Fact]
    public async Task ASuggestionWithoutSources_ReadsEmptySources_AndADefaultSource() {
        handler.On(HttpMethod.Get, SuggestionsUri).WithBody(
            """[{"sources":null,"account":{"id":"7","username":"erin","acct":"erin"}}]""");

        var suggestion = (await handler.CreateMastodonClient().Suggestions.GetAsync()).Single();

        suggestion.Sources.Should().BeEmpty();
        suggestion.Source.Value.Should().BeNull();
        suggestion.Account.Username.Should().Be("erin");
    }

    [Fact]
    public void TheSuggestionSources_HaveTheirWireStrings() {
        AccountSuggestionSource.Featured.Value.Should().Be("featured");
        AccountSuggestionSource.MostFollowed.Value.Should().Be("most_followed");
        AccountSuggestionSource.MostInteractions.Value.Should().Be("most_interactions");
        AccountSuggestionSource.SimilarToRecentlyFollowed.Value.Should().Be("similar_to_recently_followed");
        AccountSuggestionSource.FriendsOfFriends.Value.Should().Be("friends_of_friends");
        AccountSuggestionSource.Staff.Value.Should().Be("staff");
        AccountSuggestionSource.PastInteractions.Value.Should().Be("past_interactions");
        AccountSuggestionSource.Global.Value.Should().Be("global");
    }

    [Fact]
    public async Task Suggestions_WithoutAToken_AreUnauthorized() {
        handler.On(HttpMethod.Get, SuggestionsUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Suggestions.GetAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    [Fact]
    public async Task LegacySuggestions_SendTheV1PathAndLimit_AndReadTheAccounts() {
        handler.On(HttpMethod.Get, LegacySuggestionsUri).WithFixture("mastodon/accounts-list.json");

        var accounts = await handler.CreateMastodonClient().Suggestions.GetLegacyAsync(limit: 5);

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/suggestions");
        request.Uri.Query.Should().Be("?limit=5");
        accounts.Select(account => account.Username).Should().Equal("bob", "carol");
    }

    [Fact]
    public async Task Remove_DeletesTheEscapedAccount_WithoutABody() {
        const string uri = LegacySuggestionsUri + "/01HZ%2FX";
        handler.On(HttpMethod.Delete, uri).WithBody("{}");

        await handler.CreateMastodonClient().Suggestions.RemoveAsync("01HZ/X");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Header("Authorization").Should().Be("Bearer token");
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Remove_AnEmptyAccountId_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Suggestions.RemoveAsync("");

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("accountId");
        handler.Requests.Should().BeEmpty();
    }
}
