using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class ListsApiTests {
    private const string ListsUri = "https://social.example.com/api/v1/lists";
    private const string ListUri = ListsUri + "/12249";
    private const string ListAccountsUri = ListUri + "/accounts";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetAll_ReadsTheLists() {
        handler.On(HttpMethod.Get, ListsUri).WithFixture("mastodon/lists.json");

        var lists = await handler.CreateMastodonClient().Lists.GetAllAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ListsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        lists.Select(list => list.Title).Should().Equal("Railway friends", "Tea people");
        lists[0].RepliesPolicy.Should().Be(ListRepliesPolicy.List);
        lists[0].Exclusive.Should().BeTrue();
        lists[1].RepliesPolicy.Should().Be(ListRepliesPolicy.Followed);
        lists[1].Exclusive.Should().BeFalse();
    }

    [Fact]
    public async Task GetAll_WithNoList_IsEmpty() {
        handler.On(HttpMethod.Get, ListsUri).WithBody("[]");

        var lists = await handler.CreateMastodonClient().Lists.GetAllAsync();

        lists.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_ReadsTheList_WithItsRepliesPolicy_AndExclusiveFlag() {
        handler.On(HttpMethod.Get, ListUri).WithFixture("mastodon/list.json");

        var list = await handler.CreateMastodonClient().Lists.GetAsync("12249");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ListUri);
        list.Id.Should().Be("12249");
        list.Title.Should().Be("Railway friends");
        list.RepliesPolicy.Should().Be(ListRepliesPolicy.None);
        list.Exclusive.Should().BeTrue();
    }

    [Fact]
    public async Task Get_KeepsARepliesPolicyTheLibraryDoesNotKnow() {
        handler.On(HttpMethod.Get, ListUri).WithBody("""{"id":"12249","title":"Mixed","replies_policy":"mutuals"}""");

        var list = await handler.CreateMastodonClient().Lists.GetAsync("12249");

        list.RepliesPolicy.Value.Should().Be("mutuals");
        list.RepliesPolicy.Should().NotBe(ListRepliesPolicy.List);
    }

    [Fact]
    public async Task Get_OfAnUnknownList_IsNotFound() {
        handler.On(HttpMethod.Get, ListsUri + "/1").WithStatus(HttpStatusCode.NotFound).WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Lists.GetAsync("1");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task Create_PostsEverySetting_AsJson() {
        handler.On(HttpMethod.Post, ListsUri).WithFixture("mastodon/list.json");
        var parameters = new ListParameters {
            Title = "Railway friends",
            RepliesPolicy = ListRepliesPolicy.None,
            Exclusive = true,
        };

        var list = await handler.CreateMastodonClient().Lists.CreateAsync(parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(ListsUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"title":"Railway friends","replies_policy":"none","exclusive":true}""");
        list.Id.Should().Be("12249");
    }

    [Fact]
    public async Task Create_WithATitleAlone_LeavesTheSettingsOut() {
        handler.On(HttpMethod.Post, ListsUri).WithFixture("mastodon/list.json");

        await handler.CreateMastodonClient().Lists.CreateAsync(new ListParameters { Title = "Railway friends" });

        AssertJson(handler.Requests.Single().Body, """{"title":"Railway friends"}""");
    }

    [Fact]
    public async Task Create_WithARepliesPolicyWithoutAValue_LeavesItOut() {
        handler.On(HttpMethod.Post, ListsUri).WithFixture("mastodon/list.json");

        await handler.CreateMastodonClient().Lists.CreateAsync(
            new ListParameters { Title = "Railway friends", RepliesPolicy = default(ListRepliesPolicy), Exclusive = false });

        AssertJson(handler.Requests.Single().Body, """{"title":"Railway friends","exclusive":false}""");
    }

    [Fact]
    public async Task Create_SendsARepliesPolicyTheLibraryDoesNotKnow_AsGiven() {
        handler.On(HttpMethod.Post, ListsUri).WithFixture("mastodon/list.json");

        await handler.CreateMastodonClient().Lists.CreateAsync(
            new ListParameters { Title = "Mixed", RepliesPolicy = new ListRepliesPolicy("mutuals") });

        AssertJson(handler.Requests.Single().Body, """{"title":"Mixed","replies_policy":"mutuals"}""");
    }

    [Fact]
    public async Task Create_RefusedByTheServer_IsAValidationError() {
        handler.On(HttpMethod.Post, ListsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: You have reached the maximum number of lists"}""");

        var act = () => handler.CreateMastodonClient().Lists.CreateAsync(new ListParameters { Title = "One more" });

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyTitle_IsRefused_BeforeAnythingIsSent(string title) {
        var client = handler.CreateMastodonClient();
        var parameters = new ListParameters { Title = title };

        var create = () => client.Lists.CreateAsync(parameters);
        var update = () => client.Lists.UpdateAsync("12249", parameters);

        (await create.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await update.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task NullParameters_AreRefused() {
        var client = handler.CreateMastodonClient();

        var create = () => client.Lists.CreateAsync(null!);
        var update = () => client.Lists.UpdateAsync("12249", null!);

        await create.Should().ThrowAsync<ArgumentNullException>();
        await update.Should().ThrowAsync<ArgumentNullException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_PutsTheSettings_ToTheList() {
        handler.On(HttpMethod.Put, ListUri).WithFixture("mastodon/list.json");
        var parameters = new ListParameters { Title = "Railway friends", RepliesPolicy = ListRepliesPolicy.None };

        var list = await handler.CreateMastodonClient().Lists.UpdateAsync("12249", parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(ListUri);
        AssertJson(request.Body, """{"title":"Railway friends","replies_policy":"none"}""");
        list.RepliesPolicy.Should().Be(ListRepliesPolicy.None);
    }

    [Fact]
    public async Task Delete_SendsADelete_ToTheList() {
        handler.On(HttpMethod.Delete, ListUri).WithBody("{}");

        await handler.CreateMastodonClient().Lists.DeleteAsync("12249");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(ListUri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task GetAccounts_WithoutPaging_SendsNoParameter_AndReadsTheAccounts() {
        handler.On(HttpMethod.Get, ListAccountsUri).WithFixture("mastodon/accounts-list.json");

        var page = await handler.CreateMastodonClient().Lists.GetAccountsAsync("12249");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ListAccountsUri);
        page.Items.Should().NotBeEmpty();
        page.Items[0].Acct.Should().Be("bob@example.org");
    }

    [Fact]
    public async Task GetAccounts_SendsItsPaging_AndReadsItsNeighbors() {
        handler.On(HttpMethod.Get, ListAccountsUri)
            .WithFixture("mastodon/accounts-list.json")
            .WithHeader(
                "Link",
                $"<{ListAccountsUri}?max_id=4471>; rel=\"next\", <{ListAccountsUri}?min_id=4502>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Lists.GetAccountsAsync("12249", Paging.Older("4503", 80));

        handler.Requests.Single().Uri.Query.Should().Be("?max_id=4503&limit=80");
        page.Next.Should().Be(new Paging(MaxId: "4471"));
        page.Previous.Should().Be(new Paging(MinId: "4502"));
    }

    [Fact]
    public async Task GetAccounts_WithALimitOfZero_AsksForEveryMember() {
        handler.On(HttpMethod.Get, ListAccountsUri).WithFixture("mastodon/accounts-list.json");

        await handler.CreateMastodonClient().Lists.GetAccountsAsync("12249", Paging.Latest(0));

        handler.Requests.Single().Uri.Query.Should().Be("?limit=0");
    }

    [Fact]
    public async Task AddAccounts_PostsTheAccountIds_AsJson() {
        handler.On(HttpMethod.Post, ListAccountsUri).WithBody("{}");

        await handler.CreateMastodonClient().Lists.AddAccountsAsync(
            "12249", ["109302436954721990", "109302436954721991"]);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(ListAccountsUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"account_ids":["109302436954721990","109302436954721991"]}""");
    }

    [Fact]
    public async Task AddAccounts_OfAnAccountTheUserDoesNotFollow_IsAValidationError() {
        handler.On(HttpMethod.Post, ListAccountsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: Account follow relationship missing"}""");

        var act = () => handler.CreateMastodonClient().Lists.AddAccountsAsync("12249", ["1"]);

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Fact]
    public async Task RemoveAccounts_SendsADelete_WithTheAccountIds() {
        handler.On(HttpMethod.Delete, ListAccountsUri).WithBody("{}");

        await handler.CreateMastodonClient().Lists.RemoveAccountsAsync("12249", ["109302436954721990"]);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(ListAccountsUri);
        AssertJson(request.Body, """{"account_ids":["109302436954721990"]}""");
    }

    [Fact]
    public async Task AddingOrRemovingNoAccount_SendsNothing() {
        var client = handler.CreateMastodonClient();

        await client.Lists.AddAccountsAsync("12249", []);
        await client.Lists.RemoveAccountsAsync("12249", []);

        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEmptyAccountId_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();

        var add = () => client.Lists.AddAccountsAsync("12249", ["1", ""]);
        var remove = () => client.Lists.RemoveAccountsAsync("12249", ["1", null!]);
        var none = () => client.Lists.AddAccountsAsync("12249", null!);

        (await add.Should().ThrowAsync<ArgumentException>()).WithParameterName("accountIds");
        (await remove.Should().ThrowAsync<ArgumentException>()).WithParameterName("accountIds");
        (await none.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("accountIds");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnId_IsEscapedInThePath() {
        handler.On(HttpMethod.Get, ListsUri + "/a%2Fb").WithFixture("mastodon/list.json");

        await handler.CreateMastodonClient().Lists.GetAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(ListsUri + "/a%2Fb");
    }

    [Fact]
    public async Task AnEmptyListId_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();
        var parameters = new ListParameters { Title = "Railway friends" };

        Func<Task>[] calls = [
            () => client.Lists.GetAsync(string.Empty),
            () => client.Lists.UpdateAsync(string.Empty, parameters),
            () => client.Lists.DeleteAsync(string.Empty),
            () => client.Lists.GetAccountsAsync(string.Empty),
            () => client.Lists.AddAccountsAsync(string.Empty, ["1"]),
            () => client.Lists.RemoveAccountsAsync(string.Empty, ["1"]),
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
