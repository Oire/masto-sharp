using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class NotificationPolicyTests {
    private const string Base = "https://social.example.com";
    private const string PolicyUri = Base + "/api/v2/notifications/policy";
    private const string RequestsUri = Base + "/api/v1/notifications/requests";
    private const string RequestUri = RequestsUri + "/8812";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetPolicy_ReadsEverySetting_AndTheSummary() {
        handler.On(HttpMethod.Get, PolicyUri).WithFixture("mastodon/notification-policy.json");

        var policy = await handler.CreateMastodonClient().Notifications.GetPolicyAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(PolicyUri);
        request.Header("Authorization").Should().Be("Bearer token");
        policy.ForNotFollowing.Should().Be(NotificationPolicyValue.Accept);
        policy.ForNotFollowers.Should().Be(NotificationPolicyValue.Filter);
        policy.ForNewAccounts.Should().Be(NotificationPolicyValue.Filter);
        policy.ForPrivateMentions.Should().Be(NotificationPolicyValue.Drop);
        policy.ForLimitedAccounts.Should().Be(NotificationPolicyValue.Filter);
        policy.Summary.PendingRequestsCount.Should().Be(2);
        policy.Summary.PendingNotificationsCount.Should().Be(4);
    }

    [Fact]
    public async Task GetPolicy_KeepsAValueTheLibraryDoesNotKnow_AndAMissingSummaryReadsAsZeros() {
        handler.On(HttpMethod.Get, PolicyUri).WithBody(
            """{"for_not_following":"quarantine","for_not_followers":"accept","summary":null}""");

        var policy = await handler.CreateMastodonClient().Notifications.GetPolicyAsync();

        policy.ForNotFollowing.Value.Should().Be("quarantine");
        policy.ForNotFollowing.Should().NotBe(NotificationPolicyValue.Accept);
        policy.ForNotFollowing.Should().NotBe(NotificationPolicyValue.Filter);
        policy.ForNotFollowing.Should().NotBe(NotificationPolicyValue.Drop);
        policy.ForNotFollowers.Should().Be(NotificationPolicyValue.Accept);
        policy.ForNewAccounts.Value.Should().BeNull();
        policy.Summary.PendingRequestsCount.Should().Be(0);
        policy.Summary.PendingNotificationsCount.Should().Be(0);
    }

    [Fact]
    public async Task GetPolicy_OnAServerWithoutIt_IsNotFound() {
        handler.On(HttpMethod.Get, PolicyUri).WithStatus(HttpStatusCode.NotFound).WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Notifications.GetPolicyAsync();

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task UpdatePolicy_PatchesEverySetting_AsJson() {
        handler.On(HttpMethod.Patch, PolicyUri).WithFixture("mastodon/notification-policy.json");
        var parameters = new NotificationPolicyParameters {
            ForNotFollowing = NotificationPolicyValue.Accept,
            ForNotFollowers = NotificationPolicyValue.Filter,
            ForNewAccounts = NotificationPolicyValue.Filter,
            ForPrivateMentions = NotificationPolicyValue.Drop,
            ForLimitedAccounts = NotificationPolicyValue.Filter,
        };

        var policy = await handler.CreateMastodonClient().Notifications.UpdatePolicyAsync(parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Patch);
        request.Uri.AbsoluteUri.Should().Be(PolicyUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {"for_not_following":"accept","for_not_followers":"filter","for_new_accounts":"filter",
             "for_private_mentions":"drop","for_limited_accounts":"filter"}
            """);
        policy.ForPrivateMentions.Should().Be(NotificationPolicyValue.Drop);
        policy.Summary.PendingRequestsCount.Should().Be(2);
    }

    [Fact]
    public async Task UpdatePolicy_SendsOnlyTheSettingsGiven() {
        handler.On(HttpMethod.Patch, PolicyUri).WithFixture("mastodon/notification-policy.json");

        await handler.CreateMastodonClient().Notifications.UpdatePolicyAsync(
            new NotificationPolicyParameters {
                ForPrivateMentions = NotificationPolicyValue.Drop,
                ForNewAccounts = default(NotificationPolicyValue),
            });

        AssertJson(handler.Requests.Single().Body, """{"for_private_mentions":"drop"}""");
    }

    [Fact]
    public async Task UpdatePolicy_SendsAValueTheLibraryDoesNotKnow_AsGiven() {
        handler.On(HttpMethod.Patch, PolicyUri).WithFixture("mastodon/notification-policy.json");

        await handler.CreateMastodonClient().Notifications.UpdatePolicyAsync(
            new NotificationPolicyParameters { ForNotFollowing = new NotificationPolicyValue("quarantine") });

        AssertJson(handler.Requests.Single().Body, """{"for_not_following":"quarantine"}""");
    }

    [Fact]
    public async Task UpdatePolicy_ThatChangesNothing_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();

        var empty = () => client.Notifications.UpdatePolicyAsync(new NotificationPolicyParameters());
        var valueless = () => client.Notifications.UpdatePolicyAsync(
            new NotificationPolicyParameters { ForLimitedAccounts = default(NotificationPolicyValue) });
        var none = () => client.Notifications.UpdatePolicyAsync(null!);

        (await empty.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await valueless.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        (await none.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdatePolicy_RefusedByTheServer_IsAValidationError() {
        handler.On(HttpMethod.Patch, PolicyUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: For not following is not included in the list"}""");

        var act = () => handler.CreateMastodonClient().Notifications.UpdatePolicyAsync(
            new NotificationPolicyParameters { ForNotFollowing = new NotificationPolicyValue("quarantine") });

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Fact]
    public async Task GetRequests_WithoutPaging_SendsNoParameter_AndReadsTheRequests() {
        handler.On(HttpMethod.Get, RequestsUri).WithFixture("mastodon/notification-requests.json");

        var page = await handler.CreateMastodonClient().Notifications.GetRequestsAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(RequestsUri);
        page.Items.Should().HaveCount(2);

        var withStatus = page.Items[0];
        withStatus.Id.Should().Be("8812");
        withStatus.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 1, 9, 14, 0, TimeSpan.Zero));
        withStatus.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 21, 40, 0, TimeSpan.Zero));
        withStatus.NotificationsCount.Should().Be(3);
        withStatus.Account.Acct.Should().Be("dave@example.net");
        withStatus.LastStatus.Should().NotBeNull();
        withStatus.LastStatus!.Id.Should().Be("113597900000000120");
        withStatus.LastStatus.Visibility.Should().Be(StatusVisibility.Direct);

        var withoutStatus = page.Items[1];
        withoutStatus.NotificationsCount.Should().Be(1);
        withoutStatus.Account.Acct.Should().Be("erin@example.org");
        withoutStatus.LastStatus.Should().BeNull();
    }

    [Fact]
    public async Task GetRequests_SendsItsPaging_AndReadsItsNeighbors() {
        handler.On(HttpMethod.Get, RequestsUri)
            .WithFixture("mastodon/notification-requests.json")
            .WithHeader("Link", $"<{RequestsUri}?max_id=8790>; rel=\"next\", <{RequestsUri}?min_id=8812>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Notifications.GetRequestsAsync(Paging.Older("8900", 80));

        handler.Requests.Single().Uri.Query.Should().Be("?max_id=8900&limit=80");
        page.Next.Should().Be(new Paging(MaxId: "8790"));
        page.Previous.Should().Be(new Paging(MinId: "8812"));
    }

    [Fact]
    public async Task GetRequest_ReadsOneRequest() {
        handler.On(HttpMethod.Get, RequestUri).WithBody(
            """
            {"id":"8812","created_at":"2026-12-01T09:14:00.000Z","updated_at":"2026-12-03T21:40:00.000Z",
             "notifications_count":"12","account":{"id":"109302436954722101","username":"dave","acct":"dave@example.net"},
             "last_status":null}
            """);

        var notificationRequest = await handler.CreateMastodonClient().Notifications.GetRequestAsync("8812");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(RequestUri);
        notificationRequest.Id.Should().Be("8812");
        notificationRequest.NotificationsCount.Should().Be(12);
        notificationRequest.Account.Acct.Should().Be("dave@example.net");
        notificationRequest.LastStatus.Should().BeNull();
    }

    [Fact]
    public async Task GetRequest_OfAnUnknownRequest_IsNotFound() {
        handler.On(HttpMethod.Get, RequestsUri + "/1").WithStatus(HttpStatusCode.NotFound).WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Notifications.GetRequestAsync("1");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task AcceptRequest_PostsToItsAcceptPath_WithNoBody() {
        handler.On(HttpMethod.Post, RequestUri + "/accept").WithBody("{}");

        await handler.CreateMastodonClient().Notifications.AcceptRequestAsync("8812");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(RequestUri + "/accept");
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task DismissRequest_PostsToItsDismissPath_WithNoBody() {
        handler.On(HttpMethod.Post, RequestUri + "/dismiss").WithBody("{}");

        await handler.CreateMastodonClient().Notifications.DismissRequestAsync("8812");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(RequestUri + "/dismiss");
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task AcceptRequests_PostsTheIds_AsJson() {
        handler.On(HttpMethod.Post, RequestsUri + "/accept").WithBody("{}");

        await handler.CreateMastodonClient().Notifications.AcceptRequestsAsync(["8812", "8790"]);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(RequestsUri + "/accept");
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"id":["8812","8790"]}""");
    }

    [Fact]
    public async Task DismissRequests_PostsTheIds_AsJson() {
        handler.On(HttpMethod.Post, RequestsUri + "/dismiss").WithBody("{}");

        await handler.CreateMastodonClient().Notifications.DismissRequestsAsync(["8790"]);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(RequestsUri + "/dismiss");
        AssertJson(request.Body, """{"id":["8790"]}""");
    }

    [Fact]
    public async Task AcceptingOrDismissingNoRequest_SendsNothing() {
        var client = handler.CreateMastodonClient();

        await client.Notifications.AcceptRequestsAsync([]);
        await client.Notifications.DismissRequestsAsync([]);

        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEmptyIdAmongSeveral_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();

        var accept = () => client.Notifications.AcceptRequestsAsync(["8812", ""]);
        var dismiss = () => client.Notifications.DismissRequestsAsync(["8812", null!]);
        var none = () => client.Notifications.AcceptRequestsAsync(null!);

        (await accept.Should().ThrowAsync<ArgumentException>()).WithParameterName("ids");
        (await dismiss.Should().ThrowAsync<ArgumentException>()).WithParameterName("ids");
        (await none.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("ids");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEmptyRequestId_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();

        Func<Task>[] calls = [
            () => client.Notifications.GetRequestAsync(string.Empty),
            () => client.Notifications.AcceptRequestAsync(string.Empty),
            () => client.Notifications.DismissRequestAsync(string.Empty),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        }

        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task ARequestId_IsEscapedInThePath() {
        handler.On(HttpMethod.Post, RequestsUri + "/a%2Fb/accept").WithBody("{}");

        await handler.CreateMastodonClient().Notifications.AcceptRequestAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(RequestsUri + "/a%2Fb/accept");
    }

    [Theory]
    [InlineData("""{"merged":true}""", true)]
    [InlineData("""{"merged":false}""", false)]
    public async Task GetRequestsMerged_ReadsTheFlag(string body, bool expected) {
        handler.On(HttpMethod.Get, RequestsUri + "/merged").WithBody(body);

        var merged = await handler.CreateMastodonClient().Notifications.GetRequestsMergedAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(RequestsUri + "/merged");
        merged.Should().Be(expected);
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
