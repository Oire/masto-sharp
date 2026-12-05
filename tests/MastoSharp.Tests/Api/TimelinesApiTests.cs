using System.Net;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class TimelinesApiTests {
    private const string Base = "https://social.example.com";
    private const string HomeUri = Base + "/api/v1/timelines/home";
    private const string PublicUri = Base + "/api/v1/timelines/public";
    private const string BookmarksUri = Base + "/api/v1/bookmarks";

    // The favorites list's path spells the word the British way; WireNames holds it.
    private const string FavoritesUri = Base + "/api/v1/" + WireNames.Favorites;

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetHome_WithoutFilters_SendsNoParameter() {
        handler.On(HttpMethod.Get, HomeUri).WithFixture("mastodon/timeline-home.json");

        await handler.CreateMastodonClient().Timelines.GetHomeAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(HomeUri);
        request.Header("Authorization").Should().Be("Bearer token");
    }

    [Fact]
    public async Task GetHome_WithFiltersOff_SendsNoParameter() {
        handler.On(HttpMethod.Get, HomeUri).WithFixture("mastodon/timeline-home.json");

        await handler.CreateMastodonClient().Timelines.GetHomeAsync(new HomeTimelineParameters());

        handler.Requests.Single().Uri.Query.Should().BeEmpty();
    }

    [Theory]
    [InlineData(nameof(HomeTimelineParameters.ExcludeDirect), "exclude_direct=true")]
    [InlineData(nameof(HomeTimelineParameters.ExcludeReblogs), "exclude_reblogs=true")]
    [InlineData(nameof(HomeTimelineParameters.ExcludeQuotes), "exclude_quotes=true")]
    [InlineData(nameof(HomeTimelineParameters.ExcludeReplies), "exclude_replies=true")]
    public async Task GetHome_SendsEachFilter_OnlyWhenTrue(string filter, string expectedQuery) {
        handler.On(HttpMethod.Get, HomeUri).WithFixture("mastodon/timeline-home.json");
        var parameters = filter switch {
            nameof(HomeTimelineParameters.ExcludeDirect) => new HomeTimelineParameters { ExcludeDirect = true },
            nameof(HomeTimelineParameters.ExcludeReblogs) => new HomeTimelineParameters { ExcludeReblogs = true },
            nameof(HomeTimelineParameters.ExcludeQuotes) => new HomeTimelineParameters { ExcludeQuotes = true },
            _ => new HomeTimelineParameters { ExcludeReplies = true },
        };

        await handler.CreateMastodonClient().Timelines.GetHomeAsync(parameters);

        handler.Requests.Single().Uri.Query.Should().Be("?" + expectedQuery);
    }

    [Fact]
    public async Task GetHome_WithEveryFilterAndPaging_SendsThemAll() {
        handler.On(HttpMethod.Get, HomeUri).WithFixture("mastodon/timeline-home.json");
        var parameters = new HomeTimelineParameters {
            ExcludeDirect = true,
            ExcludeReblogs = true,
            ExcludeQuotes = true,
            ExcludeReplies = true,
        };

        await handler.CreateMastodonClient().Timelines.GetHomeAsync(parameters, Paging.Older("200", 40));

        handler.Requests.Single().Uri.Query.Should().Be(
            "?exclude_direct=true&exclude_reblogs=true&exclude_quotes=true&exclude_replies=true&max_id=200&limit=40");
    }

    [Fact]
    public async Task GetHome_ReadsThePosts_NewestFirst() {
        handler.On(HttpMethod.Get, HomeUri).WithFixture("mastodon/timeline-home.json");

        var page = await handler.CreateMastodonClient().Timelines.GetHomeAsync();

        page.Items.Should().HaveCount(2);

        var boost = page.Items[0];
        boost.Id.Should().Be("113597900000000001");
        boost.Account.Acct.Should().Be("bob@example.org");
        boost.Reblog.Should().NotBeNull();
        boost.Reblog!.Id.Should().Be("113597841203456790");
        boost.Reblog.Content.Should().Be("<p>The night train leaves at nine.</p>");
        boost.Reblog.Reblogged.Should().BeTrue();
        boost.Pinned.Should().BeNull();

        var own = page.Items[1];
        own.Id.Should().Be("113597841203456789");
        own.Visibility.Should().Be(StatusVisibility.Private);
        own.Application!.Name.Should().Be("Example Client");
        own.FavoritesCount.Should().Be(5);
        own.Favorited.Should().BeTrue();
        own.Bookmarked.Should().BeTrue();
        own.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 14, 22, 5, 123, TimeSpan.Zero));
    }

    [Fact]
    public async Task APage_ReadsItsNeighbors_FromTheLinkHeader() {
        handler.On(HttpMethod.Get, HomeUri)
            .WithFixture("mastodon/timeline-home.json")
            .WithHeader(
                "Link",
                $"<{HomeUri}?max_id=113597841203456789>; rel=\"next\", <{HomeUri}?min_id=113597900000000001>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Timelines.GetHomeAsync();

        page.Next.Should().Be(new Paging(MaxId: "113597841203456789"));
        page.Previous.Should().Be(new Paging(MinId: "113597900000000001"));
    }

    [Fact]
    public async Task APage_WithoutALinkHeader_HasNoNeighbors() {
        handler.On(HttpMethod.Get, HomeUri).WithFixture("mastodon/timeline-home.json");

        var page = await handler.CreateMastodonClient().Timelines.GetHomeAsync();

        page.Next.Should().BeNull();
        page.Previous.Should().BeNull();
    }

    [Fact]
    public async Task GetPublic_WithoutParameters_SendsNoParameter() {
        handler.On(HttpMethod.Get, PublicUri).WithFixture("mastodon/timeline-public.json");

        var page = await handler.CreateMastodonClient().Timelines.GetPublicAsync();

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(PublicUri);
        page.Items.Should().HaveCount(2);
        page.Items[0].Tags.Should().ContainSingle().Which.Name.Should().Be("trains");
        page.Items[0].QuotesCount.Should().Be(1);
        page.Items[1].Account.Acct.Should().Be("bob@example.org");
        page.Items[1].Favorited.Should().BeNull();
        page.Items[1].Filtered.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPublic_SendsItsFiltersAndPaging() {
        handler.On(HttpMethod.Get, PublicUri).WithFixture("mastodon/timeline-public.json");

        await handler.CreateMastodonClient().Timelines.GetPublicAsync(
            new PublicTimelineParameters { Local = true, Remote = true, OnlyMedia = true },
            new Paging(MaxId: "300", SinceId: "100", Limit: 20));

        handler.Requests.Single().Uri.Query.Should().Be(
            "?local=true&remote=true&only_media=true&max_id=300&since_id=100&limit=20");
    }

    [Fact]
    public async Task AnAnonymousClient_SendsNoAuthorization() {
        handler.On(HttpMethod.Get, PublicUri).WithFixture("mastodon/timeline-public.json");

        await handler.CreateMastodonClient(accessToken: null).Timelines.GetPublicAsync(new() { Local = true });

        var request = handler.Requests.Single();
        request.Uri.Query.Should().Be("?local=true");
        request.Header("Authorization").Should().BeNull();
    }

    [Fact]
    public async Task APublicTimelineRefusedToAnonymousReaders_IsAValidationError() {
        handler.On(HttpMethod.Get, PublicUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"This method requires an authenticated user"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Timelines.GetPublicAsync();

        (await act.Should().ThrowAsync<MastodonValidationException>())
            .Which.Error.Should().Be("This method requires an authenticated user");
    }

    [Fact]
    public async Task APublicTimelineRefusedWith401_IsUnauthorized() {
        handler.On(HttpMethod.Get, PublicUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"This method requires an authenticated user"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Timelines.GetPublicAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    [Fact]
    public async Task GetHashtag_EscapesTheTag_AndSendsItsParameters() {
        const string uri = Base + "/api/v1/timelines/tag/caf%C3%A9";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/timeline-public.json");
        var parameters = new HashtagTimelineParameters {
            Any = ["tea", "coffee"],
            All = ["morning"],
            None = ["decaf"],
            Local = true,
            Remote = true,
            OnlyMedia = true,
        };

        await handler.CreateMastodonClient().Timelines.GetHashtagAsync("café", parameters, Paging.Latest(5));

        var request = handler.Requests.Single();
        request.Uri.AbsoluteUri.Should().StartWith(uri + "?");
        request.Uri.Query.Should().Be(
            "?any[]=tea&any[]=coffee&all[]=morning&none[]=decaf&local=true&remote=true&only_media=true&limit=5");
    }

    [Fact]
    public async Task GetHashtag_RemovesALeadingHash_AndSendsNoEmptyList() {
        const string uri = Base + "/api/v1/timelines/tag/trains";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/timeline-public.json");

        await handler.CreateMastodonClient().Timelines.GetHashtagAsync("#trains", new HashtagTimelineParameters());

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task GetHashtag_ATagGoToSocialHasNeverSeen_IsNotFound() {
        // GoToSocial answers 404 for a hashtag no post on it has carried.
        handler.On(HttpMethod.Get, Base + "/api/v1/timelines/tag/neverseen")
            .WithStatus(HttpStatusCode.NotFound)
            .WithBody("""{"error":"Not Found"}""");

        var act = () => handler.CreateMastodonClient().Timelines.GetHashtagAsync("neverseen");

        (await act.Should().ThrowAsync<MastodonNotFoundException>())
            .Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    public async Task GetHashtag_WithoutATag_IsRefused(string tag) {
        var act = () => handler.CreateMastodonClient().Timelines.GetHashtagAsync(tag);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetList_SendsTheListInThePath() {
        const string uri = Base + "/api/v1/timelines/list/42";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/timeline-home.json");

        var page = await handler.CreateMastodonClient().Timelines.GetListAsync("42", Paging.Newer("100"));

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri + "?min_id=100");
        page.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetList_ForAMissingList_IsNotFound() {
        var act = () => handler.CreateMastodonClient().Timelines.GetListAsync("404");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/timelines/list/404");
    }

    [Fact]
    public async Task GetLink_SendsTheUrlAsWritten() {
        handler.On(HttpMethod.Get, Base + "/api/v1/timelines/link").WithFixture("mastodon/timeline-public.json");

        await handler.CreateMastodonClient().Timelines.GetLinkAsync(new Uri("https://news.example.org/trains?page=2"));

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/timelines/link");
        request.Uri.Query.Should().Be("?url=https%3A%2F%2Fnews.example.org%2Ftrains%3Fpage%3D2");
    }

    [Fact]
    public async Task GetLink_WithARelativeUri_IsRefused() {
        var act = () => handler.CreateMastodonClient().Timelines.GetLinkAsync(new Uri("/trains", UriKind.Relative));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetFavorites_PagesByTheServersOwnOpaqueIds() {
        handler.On(HttpMethod.Get, FavoritesUri)
            .WithFixture("mastodon/timeline-home.json")
            .WithHeader(
                "Link",
                $"<{FavoritesUri}?max_id=8051>; rel=\"next\", <{FavoritesUri}?min_id=8093>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Timelines.GetFavoritesAsync();

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(FavoritesUri);
        page.Items.Should().HaveCount(2);
        page.Next.Should().Be(new Paging(MaxId: "8051"));
        page.Previous.Should().Be(new Paging(MinId: "8093"));
    }

    [Fact]
    public async Task GetFavorites_SendsTheOpaqueIdItWasGiven() {
        handler.On(HttpMethod.Get, FavoritesUri).WithFixture("mastodon/timeline-home.json");

        await handler.CreateMastodonClient().Timelines.GetFavoritesAsync(Paging.Older("8051"));

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(FavoritesUri + "?max_id=8051");
    }

    [Fact]
    public async Task GetBookmarks_ReadsThePage_AndItsOpaqueIds() {
        handler.On(HttpMethod.Get, BookmarksUri)
            .WithFixture("mastodon/timeline-home.json")
            .WithHeader("Link", $"<{BookmarksUri}?max_id=513>; rel=\"next\"");

        var page = await handler.CreateMastodonClient().Timelines.GetBookmarksAsync(Paging.Latest(10));

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(BookmarksUri + "?limit=10");
        page.Items.Should().HaveCount(2);
        page.Next.Should().Be(new Paging(MaxId: "513"));
        page.Previous.Should().BeNull();
    }

    [Fact]
    public async Task GetBookmarks_WithoutAToken_IsUnauthorized() {
        handler.On(HttpMethod.Get, BookmarksUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Timelines.GetBookmarksAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }
}
