using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class CollectionsApiTests {
    private const string Base = "https://social.example.com/api/v1";
    private const string CollectionsUri = Base + "/collections";
    private const string CollectionId = "116131056935959117";
    private const string CollectionUri = CollectionsUri + "/" + CollectionId;
    private const string ItemsUri = CollectionUri + "/items";
    private const string AccountId = "109302436954721982";
    private const string AccountUri = Base + "/accounts/" + AccountId;

    private readonly FakeHttpHandler handler = new();

    public static TheoryData<string> KnownItemStates => ["pending", "accepted", "rejected", "revoked"];

    [Fact]
    public async Task Create_SendsEveryParameter_AndUnwrapsTheCollection() {
        handler.On(HttpMethod.Post, CollectionsUri).WithFixture("mastodon/collection.json");

        var collection = await handler.CreateMastodonClient().Collections.CreateAsync(new() {
            Name = "Railway people",
            Description = "Everyone who writes well about trains",
            Language = "en",
            TagName = "#trains",
            Sensitive = false,
            Discoverable = true,
            AccountIds = ["109302436954721990", "109302436954722010"],
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(CollectionsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        AssertJson(
            request.Body,
            """
            {"name":"Railway people","description":"Everyone who writes well about trains","language":"en",
             "tag_name":"#trains","sensitive":false,"discoverable":true,
             "account_ids":["109302436954721990","109302436954722010"]}
            """);
        AssertRailwayPeople(collection);
    }

    [Fact]
    public async Task Create_WithTheRequiredMembersAlone_SendsThemAlone() {
        handler.On(HttpMethod.Post, CollectionsUri).WithFixture("mastodon/collection.json");

        await handler.CreateMastodonClient().Collections.CreateAsync(
            new() { Name = "Railway people", Sensitive = false, Discoverable = false, AccountIds = [] });

        AssertJson(
            handler.Requests.Single().Body, """{"name":"Railway people","sensitive":false,"discoverable":false}""");
    }

    [Fact]
    public async Task Create_WithoutSensitive_IsRefusedBeforeSending_NamingIt() {
        // Mastodon 5.0 answers 422 to a new collection without sensitive and discoverable.
        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(
            new() { Name = "Railway people", Discoverable = true });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters")
            .WithMessage("*Sensitive*");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_WithoutDiscoverable_IsRefusedBeforeSending_NamingIt() {
        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(
            new() { Name = "Railway people", Sensitive = false });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters")
            .WithMessage("*Discoverable*");
        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Create_WithoutAName_IsRefusedBeforeSending(string? name) {
        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(new() { Name = name });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_WithAnEmptyAccountId_IsRefusedBeforeSending() {
        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(
            new() {
                Name = "Railway people",
                Sensitive = false,
                Discoverable = true,
                AccountIds = ["109302436954721990", string.Empty],
            });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_WithNullParameters_IsRefused() {
        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("parameters");
    }

    [Fact]
    public async Task Create_ANameTooLong_IsAValidationError_ReadFromTheNestedErrorObject() {
        handler.On(HttpMethod.Post, CollectionsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody(
                """
                {"error":{"error":"Validation failed: Name is too long (maximum is 40 characters)",
                 "details":{"name":[{"error":"ERR_TOO_LONG","description":"is too long (maximum is 40 characters)"}]}}}
                """);

        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(
            new() { Name = new string('a', 41), Sensitive = false, Discoverable = true });

        var exception = (await act.Should().ThrowAsync<MastodonValidationException>()).Which;
        exception.Error.Should().Be("Validation failed: Name is too long (maximum is 40 characters)");
        exception.Details.Should().ContainKey("name");
        exception.Details["name"].Single().Error.Should().Be("ERR_TOO_LONG");
    }

    [Fact]
    public async Task Create_AnAccountThatDoesNotAllowBeingFeatured_IsForbidden() {
        handler.On(HttpMethod.Post, CollectionsUri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This account cannot be added to collections"}""");

        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(
            new() {
                Name = "Railway people",
                Sensitive = false,
                Discoverable = true,
                AccountIds = ["109302436954722011"],
            });

        await act.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Fact]
    public async Task Create_AnAnswerWithoutTheCollection_IsAResponseError() {
        handler.On(HttpMethod.Post, CollectionsUri).WithBody("{}");

        var act = () => handler.CreateMastodonClient().Collections.CreateAsync(
            new() { Name = "Railway people", Sensitive = false, Discoverable = true });

        await act.Should().ThrowAsync<MastodonResponseException>();
    }

    [Fact]
    public async Task Get_OnAnAnonymousClient_SendsNoToken_AndReadsTheCollectionWithItsAccounts() {
        handler.On(HttpMethod.Get, CollectionUri).WithFixture("mastodon/collection-with-accounts.json");

        var result = await handler.CreateMastodonClient(accessToken: null).Collections.GetAsync(CollectionId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(CollectionUri);
        request.Header("Authorization").Should().BeNull();
        request.Body.Should().BeNull();
        AssertRailwayPeople(result.Collection);
        result.Accounts.Select(account => account.Username).Should().Equal("alice", "bob", "dave");
        result.Accounts[0].Id.Should().Be(result.Collection.AccountId);
        result.Accounts.Skip(1).Select(account => account.Id)
            .Should().Equal(result.Collection.Items.Select(item => item.AccountId));
    }

    [Fact]
    public async Task Get_EscapesTheId() {
        handler.On(HttpMethod.Get, CollectionsUri + "/a%2Fb").WithFixture("mastodon/collection-with-accounts.json");

        await handler.CreateMastodonClient().Collections.GetAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(CollectionsUri + "/a%2Fb");
    }

    [Fact]
    public async Task Get_ACollectionWhoseOwnerBlocksTheUser_IsForbidden() {
        handler.On(HttpMethod.Get, CollectionUri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Collections.GetAsync(CollectionId);

        await act.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Fact]
    public async Task GetForAccount_WithoutPaging_SendsNoQuery_AndUnwrapsTheList() {
        const string uri = AccountUri + "/collections";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/collections.json");

        var collections = await handler.CreateMastodonClient(accessToken: null).Collections.GetForAccountAsync(AccountId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Header("Authorization").Should().BeNull();
        collections.Should().HaveCount(2);
        collections[0].Name.Should().Be("Railway people");
        collections[0].Items.Single().State.Should().Be(CollectionItemState.Accepted);

        var tea = collections[1];
        tea.Name.Should().Be("Tea");
        tea.Url.Should().BeNull();
        tea.Description.Should().BeNull();
        tea.Language.Should().BeNull();
        tea.Tag.Should().BeNull();
        tea.Sensitive.Should().BeTrue();
        tea.Discoverable.Should().BeFalse();
        tea.ItemCount.Should().Be(0);
        tea.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetForAccount_SendsLimitAndOffset() {
        const string uri = AccountUri + "/collections?limit=10&offset=20";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/collections.json");

        await handler.CreateMastodonClient().Collections.GetForAccountAsync(AccountId, limit: 10, offset: 20);

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Theory]
    [InlineData("""{"collections":[]}""")]
    [InlineData("""{"collections":null}""")]
    [InlineData("{}")]
    public async Task GetForAccount_WithNoCollections_ReadsAnEmptyList(string body) {
        handler.On(HttpMethod.Get, AccountUri + "/collections").WithBody(body);

        var collections = await handler.CreateMastodonClient().Collections.GetForAccountAsync(AccountId);

        collections.Should().BeEmpty();
    }

    [Fact]
    public async Task GetContaining_AsksForTheCollectionsTheAccountIsIn_AndUnwrapsTheList() {
        const string uri = AccountUri + "/in_collections?limit=5&offset=5";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/collections.json");

        var collections = await handler.CreateMastodonClient().Collections.GetContainingAsync(
            AccountId, limit: 5, offset: 5);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Header("Authorization").Should().Be("Bearer token");
        collections.Select(collection => collection.Id).Should().Equal(CollectionId, "116131056935959201");
    }

    [Fact]
    public async Task Update_PatchesOnlyWhatIsGiven_AndUnwrapsTheCollection() {
        handler.On(HttpMethod.Patch, CollectionUri).WithFixture("mastodon/collection.json");

        var collection = await handler.CreateMastodonClient().Collections.UpdateAsync(
            CollectionId, new() { Description = "Everyone who writes well about trains", Discoverable = true });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Patch);
        request.Uri.AbsoluteUri.Should().Be(CollectionUri);
        AssertJson(request.Body, """{"description":"Everyone who writes well about trains","discoverable":true}""");
        collection.Id.Should().Be(CollectionId);
    }

    [Fact]
    public async Task Update_SendsEveryField() {
        handler.On(HttpMethod.Patch, CollectionUri).WithFixture("mastodon/collection.json");

        await handler.CreateMastodonClient().Collections.UpdateAsync(
            CollectionId,
            new() {
                Name = "Rail people",
                Description = string.Empty,
                Language = "de",
                TagName = "railways",
                Sensitive = true,
                Discoverable = false,
            });

        AssertJson(
            handler.Requests.Single().Body,
            """
            {"name":"Rail people","description":"","language":"de","tag_name":"railways",
             "sensitive":true,"discoverable":false}
            """);
    }

    [Fact]
    public async Task Update_WithAccounts_IsRefusedBeforeSending() {
        var act = () => handler.CreateMastodonClient().Collections.UpdateAsync(
            CollectionId, new() { Name = "Rail people", AccountIds = ["109302436954721990"] });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_ThatChangesNothing_IsRefusedBeforeSending() {
        var act = () => handler.CreateMastodonClient().Collections.UpdateAsync(CollectionId, new());

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Update_WithABlankName_IsRefusedBeforeSending(string name) {
        var act = () => handler.CreateMastodonClient().Collections.UpdateAsync(CollectionId, new() { Name = name });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_AnotherUsersCollection_IsForbidden() {
        handler.On(HttpMethod.Patch, CollectionUri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Collections.UpdateAsync(CollectionId, new() { Name = "Mine" });

        (await act.Should().ThrowAsync<MastodonForbiddenException>()).Which.Error.Should().Be("This action is not allowed");
    }

    [Fact]
    public async Task Delete_SendsNoBody() {
        handler.On(HttpMethod.Delete, CollectionUri).WithBody(string.Empty);

        await handler.CreateMastodonClient().Collections.DeleteAsync(CollectionId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(CollectionUri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Delete_AnotherUsersCollection_IsForbidden() {
        handler.On(HttpMethod.Delete, CollectionUri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Collections.DeleteAsync(CollectionId);

        (await act.Should().ThrowAsync<MastodonForbiddenException>()).Which.Error.Should().Be("This action is not allowed");
    }

    [Fact]
    public async Task AddAccount_PostsTheAccountId_AndUnwrapsTheItem() {
        handler.On(HttpMethod.Post, ItemsUri).WithFixture("mastodon/collection-item.json");

        var item = await handler.CreateMastodonClient().Collections.AddAccountAsync(CollectionId, "109302436954722011");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(ItemsUri);
        AssertJson(request.Body, """{"account_id":"109302436954722011"}""");
        item.Id.Should().Be("116141056635954114");
        item.AccountId.Should().Be("109302436954722011");
        item.State.Should().Be(CollectionItemState.Pending);
        item.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 9, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task AddAccount_AnAnswerWithoutTheItem_IsAResponseError() {
        handler.On(HttpMethod.Post, ItemsUri).WithBody("""{"collection_item":null}""");

        var act = () => handler.CreateMastodonClient().Collections.AddAccountAsync(CollectionId, "109302436954722011");

        await act.Should().ThrowAsync<MastodonResponseException>();
    }

    [Fact]
    public async Task AddAccount_ALocalAccountThatIsNotDiscoverable_IsForbidden() {
        handler.On(HttpMethod.Post, ItemsUri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Collections.AddAccountAsync(CollectionId, "109302436954722011");

        await act.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Fact]
    public async Task AddAccount_AnUnknownAccount_IsAValidationError() {
        handler.On(HttpMethod.Post, ItemsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"`account_id` parameter is missing"}""");

        var act = () => handler.CreateMastodonClient().Collections.AddAccountAsync(CollectionId, "1");

        (await act.Should().ThrowAsync<MastodonValidationException>()).Which.Error
            .Should().Be("`account_id` parameter is missing");
    }

    [Fact]
    public async Task RemoveItem_DeletesTheEscapedItem_WithoutABody() {
        const string uri = ItemsUri + "/116141056635954112";
        handler.On(HttpMethod.Delete, uri).WithBody(string.Empty);

        await handler.CreateMastodonClient().Collections.RemoveItemAsync(CollectionId, "116141056635954112");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Revoke_PostsToTheItemsRevokePath_WithoutABody() {
        const string uri = ItemsUri + "/116141056635954400/revoke";
        handler.On(HttpMethod.Post, uri).WithBody(string.Empty);

        await handler.CreateMastodonClient().Collections.RevokeAsync(CollectionId, "116141056635954400");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Revoke_AnItemThatIsNotTheUsers_IsForbidden() {
        handler.On(HttpMethod.Post, ItemsUri + "/116141056635954112/revoke")
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Collections.RevokeAsync(CollectionId, "116141056635954112");

        await act.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Fact]
    public async Task EveryMethod_RefusesAnEmptyId_BeforeSending() {
        var collections = handler.CreateMastodonClient().Collections;
        (Func<Task> Call, string ParamName)[] calls = [
            (() => collections.GetAsync(string.Empty), "id"),
            (() => collections.UpdateAsync(string.Empty, new() { Name = "x" }), "id"),
            (() => collections.DeleteAsync(string.Empty), "id"),
            (() => collections.GetForAccountAsync(string.Empty), "accountId"),
            (() => collections.GetContainingAsync(string.Empty), "accountId"),
            (() => collections.AddAccountAsync(string.Empty, "1"), "collectionId"),
            (() => collections.AddAccountAsync(CollectionId, string.Empty), "accountId"),
            (() => collections.RemoveItemAsync(string.Empty, "1"), "collectionId"),
            (() => collections.RemoveItemAsync(CollectionId, string.Empty), "itemId"),
            (() => collections.RevokeAsync(string.Empty, "1"), "collectionId"),
            (() => collections.RevokeAsync(CollectionId, string.Empty), "itemId"),
        ];

        foreach (var (call, paramName) in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName(paramName);
        }

        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(KnownItemStates))]
    public void EveryItemState_ReadsAsItsNamedValue(string state) {
        var item = ParseItem(state);

        var expected = state switch {
            "pending" => CollectionItemState.Pending,
            "accepted" => CollectionItemState.Accepted,
            "rejected" => CollectionItemState.Rejected,
            _ => CollectionItemState.Revoked,
        };
        item.State.Should().Be(expected);
        item.State.ToString().Should().Be(state);
    }

    [Fact]
    public void AnUnknownItemState_IsKept_AndRoundTrips() {
        var item = ParseItem("on_hold");

        item.State.Value.Should().Be("on_hold");
        item.AccountId.Should().BeNull();
        JsonSerializer.Serialize(item, MastodonJsonContext.Default.CollectionItem).Should().Contain("\"state\":\"on_hold\"");
    }

    [Fact]
    public void AStatus_ReadsItsTaggedCollections() {
        var status = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/status-tagged-collection.json"), MastodonJsonContext.Default.Status)!;

        var tagged = status.TaggedCollections.Single();
        tagged.Url.Should().Be("https://example.com/collections/116131056935959117");
        status.Content.Should().Contain(tagged.Url);
        AssertRailwayPeople(tagged);
    }

    [Fact]
    public void AStatusWithoutTaggedCollections_ReadsThemAsEmpty() {
        var status = JsonSerializer.Deserialize(Fixture.Read("mastodon/status.json"), MastodonJsonContext.Default.Status)!;

        status.TaggedCollections.Should().BeEmpty();
    }

    [Fact]
    public void AnAddedToCollectionNotification_ReadsItsCollection() {
        var notification = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/notification-added-to-collection.json"), MastodonJsonContext.Default.Notification)!;

        notification.Type.Should().Be(NotificationType.AddedToCollection);
        notification.Account.Username.Should().Be("bob");
        notification.Status.Should().BeNull();
        var collection = notification.Collection!;
        collection.Name.Should().Be("Tea people");
        collection.Local.Should().BeFalse();
        collection.Description.Should().Be("<p>Brewers worth reading</p>");
        collection.Items.Single().AccountId.Should().Be(AccountId);
    }

    [Fact]
    public void ANotificationOfAnotherType_HasNoCollection() {
        var notifications = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/notifications.json"), MastodonJsonContext.Default.IReadOnlyListNotification)!;

        notifications.Should().OnlyContain(notification => notification.Collection == null);
    }

    [Fact]
    public void ACollectionUpdateGroup_ReadsItsCollection() {
        var collection = JsonNode.Parse(Fixture.Read("mastodon/collection.json"))!["collection"]!.ToJsonString();
        var json =
            $$"""
            {"group_key":"ungrouped-9040","notifications_count":1,"type":"collection_update",
             "most_recent_notification_id":"9040","sample_account_ids":["{{AccountId}}"],"collection":{{collection}}}
            """;

        var group = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.NotificationGroup)!;

        group.Type.Should().Be(NotificationType.CollectionUpdate);
        AssertRailwayPeople(group.Collection!);
    }

    [Fact]
    public void AGroupOfAnotherType_HasNoCollection() {
        var group = JsonSerializer.Deserialize(
            """{"group_key":"ungrouped-9041","notifications_count":1,"type":"follow","most_recent_notification_id":"9041"}""",
            MastodonJsonContext.Default.NotificationGroup)!;

        group.Collection.Should().BeNull();
    }

    private static CollectionItem ParseItem(string state) =>
        JsonSerializer.Deserialize(
            $$"""{"id":"1","state":"{{state}}","created_at":"2026-12-04T09:30:00.000Z"}""",
            MastodonJsonContext.Default.CollectionItem)!;

    private static void AssertRailwayPeople(Collection collection) {
        collection.Id.Should().Be(CollectionId);
        collection.AccountId.Should().Be(AccountId);
        collection.Uri.Should().Be("https://example.com/ap/users/109302436954721982/collections/116131056935959117");
        collection.Url.Should().Be("https://example.com/collections/116131056935959117");
        collection.Name.Should().Be("Railway people");
        collection.Description.Should().Be("Everyone who writes well about trains");
        collection.Language.Should().Be("en");
        collection.Local.Should().BeTrue();
        collection.Sensitive.Should().BeFalse();
        collection.Discoverable.Should().BeTrue();
        collection.Tag.Should().Be(new ShallowTag { Name = "trains", Url = "https://example.com/tags/trains" });
        collection.ItemCount.Should().Be(2);
        collection.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 2, 10, 15, 0, TimeSpan.Zero));
        collection.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 8, 40, 12, 250, TimeSpan.Zero));
        collection.Items.Should().HaveCount(2);
        collection.Items[0].Should().Be(new CollectionItem {
            Id = "116141056635954112",
            AccountId = "109302436954721990",
            State = CollectionItemState.Accepted,
            CreatedAt = new DateTimeOffset(2026, 12, 2, 10, 15, 0, TimeSpan.Zero),
        });
        collection.Items[1].State.Should().Be(CollectionItemState.Pending);
        collection.Items[1].AccountId.Should().Be("109302436954722010");
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
