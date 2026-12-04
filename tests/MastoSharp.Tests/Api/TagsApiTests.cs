using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class TagsApiTests {
    private const string Base = "https://social.example.com/api/v1";
    private const string TagsUri = Base + "/tags";
    private const string FollowedTagsUri = Base + "/followed_tags";
    private const string FeaturedTagsUri = Base + "/featured_tags";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_EscapesANonAsciiName_AndReadsTheTag() {
        const string uri = TagsUri + "/caf%C3%A9";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/tag.json");

        var tag = await handler.CreateMastodonClient().Tags.GetAsync("café");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        tag.Id.Should().Be("802");
        tag.Name.Should().Be("café");
        tag.Url.Should().Be("https://social.example.com/tags/caf%C3%A9");
        tag.Following.Should().BeTrue();
        tag.Featuring.Should().BeFalse();
        tag.History.Should().HaveCount(2);
        tag.History[0].Day.Should().Be(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        tag.History[0].Uses.Should().Be(12);
        tag.History[0].Accounts.Should().Be(5);
        tag.History[1].Uses.Should().Be(0);
    }

    [Fact]
    public async Task Get_OnAnAnonymousClient_SendsNoToken_AndLeavesTheUsersRelationUnknown() {
        handler.On(HttpMethod.Get, TagsUri + "/trains").WithBody(
            """{"id":"411","name":"trains","url":"https://social.example.com/tags/trains","history":[]}""");

        var tag = await handler.CreateMastodonClient(accessToken: null).Tags.GetAsync("#trains");

        var request = handler.Requests.Single();
        request.Uri.AbsoluteUri.Should().Be(TagsUri + "/trains");
        request.Header("Authorization").Should().BeNull();
        tag.Following.Should().BeNull();
        tag.Featuring.Should().BeNull();
    }

    [Fact]
    public async Task Get_AnInvalidName_IsNotFound() {
        handler.On(HttpMethod.Get, TagsUri + "/two%20words")
            .WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Tags.GetAsync("two words");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(TagsUri + "/two%20words");
    }

    [Theory]
    [InlineData("follow")]
    [InlineData("unfollow")]
    [InlineData("feature")]
    [InlineData("unfeature")]
    public async Task EachAction_PostsToTheEscapedName_WithoutABody_AndReadsTheTag(string action) {
        var uri = $"{TagsUri}/%D0%BF%D0%BE%D0%B5%D0%B7%D0%B4%D0%B0/{action}";
        handler.On(HttpMethod.Post, uri).WithBody(
            """{"id":"905","name":"поезда","url":"https://social.example.com/tags/%D0%BF%D0%BE%D0%B5%D0%B7%D0%B4%D0%B0","history":[],"following":true,"featuring":true}""");
        var tags = handler.CreateMastodonClient().Tags;

        var tag = action switch {
            "follow" => await tags.FollowAsync("#поезда"),
            "unfollow" => await tags.UnfollowAsync("поезда"),
            "feature" => await tags.FeatureAsync("поезда"),
            _ => await tags.UnfeatureAsync("поезда"),
        };

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Header("Authorization").Should().Be("Bearer token");
        request.Body.Should().BeNull();
        tag.Name.Should().Be("поезда");
        tag.Following.Should().BeTrue();
        tag.Featuring.Should().BeTrue();
    }

    [Fact]
    public async Task Follow_AlreadyFollowedBeforeMastodon41_IsAValidationError() {
        handler.On(HttpMethod.Post, TagsUri + "/trains/follow")
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Duplicate record"}""");

        var act = () => handler.CreateMastodonClient().Tags.FollowAsync("trains");

        (await act.Should().ThrowAsync<MastodonValidationException>()).Which.Error.Should().Be("Duplicate record");
    }

    [Fact]
    public async Task Follow_WithoutAToken_IsUnauthorized() {
        handler.On(HttpMethod.Post, TagsUri + "/trains/follow")
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Tags.FollowAsync("trains");

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("#")]
    public async Task EveryMethod_RefusesAnEmptyName_BeforeSending(string name) {
        var client = handler.CreateMastodonClient();
        Func<Task>[] calls = [
            () => client.Tags.GetAsync(name),
            () => client.Tags.FollowAsync(name),
            () => client.Tags.UnfollowAsync(name),
            () => client.Tags.FeatureAsync(name),
            () => client.Tags.UnfeatureAsync(name),
            () => client.FeaturedTags.CreateAsync(name),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("name");
        }

        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task EveryMethod_RefusesANullName() {
        var act = () => handler.CreateMastodonClient().Tags.GetAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("name");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetFollowed_WithoutPaging_SendsNoParameter_AndReadsTheTags() {
        handler.On(HttpMethod.Get, FollowedTagsUri).WithFixture("mastodon/followed-tags.json");

        var page = await handler.CreateMastodonClient().Tags.GetFollowedAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FollowedTagsUri);
        page.Items.Select(tag => tag.Name).Should().Equal("trains", "Tea");
        page.Items.Should().OnlyContain(tag => tag.Following == true);
        page.Items[0].Featuring.Should().BeTrue();
        page.Items[0].History.Should().ContainSingle().Which.Uses.Should().Be(31);
        page.Items[1].History.Should().BeEmpty();
        page.Next.Should().BeNull();
        page.Previous.Should().BeNull();
    }

    [Fact]
    public async Task GetFollowed_SendsItsPaging_AndReadsTheOpaqueIdsOfItsNeighbors() {
        handler.On(HttpMethod.Get, FollowedTagsUri)
            .WithFixture("mastodon/followed-tags.json")
            .WithHeader(
                "Link",
                $"<{FollowedTagsUri}?max_id=52>; rel=\"next\", <{FollowedTagsUri}?since_id=58>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Tags.GetFollowedAsync(Paging.Older("59", 200));

        handler.Requests.Single().Uri.Query.Should().Be("?max_id=59&limit=200");
        page.Next.Should().Be(new Paging(MaxId: "52"));
        page.Previous.Should().Be(new Paging(SinceId: "58"));
    }

    [Fact]
    public async Task FeaturedTags_Get_ReadsTheFeaturedTags() {
        handler.On(HttpMethod.Get, FeaturedTagsUri).WithFixture("mastodon/featured-tags.json");

        var featured = await handler.CreateMastodonClient().FeaturedTags.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FeaturedTagsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        featured.Select(tag => tag.Id).Should().Equal("627", "628");
        featured[0].Name.Should().Be("trains");
        featured[0].StatusesCount.Should().Be(70);
    }

    [Fact]
    public async Task FeaturedTags_Create_PostsTheNameWithoutItsHash_AsJson() {
        handler.On(HttpMethod.Post, FeaturedTagsUri).WithBody(
            """{"id":"640","name":"café","url":"https://example.com/@alice/tagged/caf%C3%A9","statuses_count":"3","last_status_at":"2026-12-01"}""");

        var featured = await handler.CreateMastodonClient().FeaturedTags.CreateAsync("#café");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(FeaturedTagsUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"name":"café"}""");
        featured.Id.Should().Be("640");
        featured.StatusesCount.Should().Be(3);
        featured.LastStatusAt.Should().Be(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task FeaturedTags_Create_AnInvalidName_IsAValidationError() {
        handler.On(HttpMethod.Post, FeaturedTagsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: Tag is invalid"}""");

        var act = () => handler.CreateMastodonClient().FeaturedTags.CreateAsync("1234");

        (await act.Should().ThrowAsync<MastodonValidationException>())
            .Which.Error.Should().Be("Validation failed: Tag is invalid");
    }

    [Fact]
    public async Task FeaturedTags_Delete_SendsADelete_ToTheEscapedId() {
        const string uri = FeaturedTagsUri + "/a%2Fb";
        handler.On(HttpMethod.Delete, uri).WithBody("{}");

        await handler.CreateMastodonClient().FeaturedTags.DeleteAsync("a/b");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task FeaturedTags_Delete_RefusesAnEmptyId_AndAnUnknownOneIsNotFound() {
        handler.On(HttpMethod.Delete, FeaturedTagsUri + "/999")
            .WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");
        var featuredTags = handler.CreateMastodonClient().FeaturedTags;

        var empty = () => featuredTags.DeleteAsync(string.Empty);
        var unknown = () => featuredTags.DeleteAsync("999");

        (await empty.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        handler.Requests.Should().BeEmpty();
        await unknown.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task FeaturedTags_GetSuggestions_ReadsTheTags() {
        const string uri = FeaturedTagsUri + "/suggestions";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/followed-tags.json");

        var suggestions = await handler.CreateMastodonClient().FeaturedTags.GetSuggestionsAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        suggestions.Select(tag => tag.Name).Should().Equal("trains", "Tea");
    }

    [Fact]
    public async Task FeaturedTags_GetSuggestions_WithNone_IsEmpty() {
        handler.On(HttpMethod.Get, FeaturedTagsUri + "/suggestions").WithBody("[]");

        var suggestions = await handler.CreateMastodonClient().FeaturedTags.GetSuggestionsAsync();

        suggestions.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
