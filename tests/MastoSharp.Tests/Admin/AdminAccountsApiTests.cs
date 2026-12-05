using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Admin;

public class AdminAccountsApiTests {
    private const string V1Uri = "https://social.example.com/api/v1/admin/accounts";
    private const string V2Uri = "https://social.example.com/api/v2/admin/accounts";
    private const string AccountId = "109302436954721982";
    private const string AccountUri = V1Uri + "/" + AccountId;

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_SendsEveryFilter_WithTheRoleIdsAsAnArray_AndItsPaging() {
        handler.On(HttpMethod.Get, V2Uri)
            .WithFixture("mastodon/admin-accounts.json")
            .WithHeader(
                "Link",
                $"<{V2Uri}?max_id=109302436954722019>; rel=\"next\", "
                + $"<{V2Uri}?min_id=113600011122233344>; rel=\"prev\"");
        var parameters = new AdminAccountParameters {
            Origin = AdminAccountOrigin.Local,
            Status = AdminAccountStatus.Pending,
            Permissions = AdminAccountPermissions.Staff,
            RoleIds = ["3", "-99"],
            InvitedBy = "109302436954721001",
            Username = "carol",
            DisplayName = "Carol B",
            ByDomain = "example.com",
            Email = "carol@example.com",
            Ip = "198.51.100.7",
        };

        var page = await handler.CreateMastodonClient().Admin.Accounts.GetAsync(
            parameters, Paging.Older("113600011122233345", 200));

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.GetLeftPart(UriPartial.Path).Should().Be(V2Uri);
        request.Uri.Query.Should().Be(
            "?origin=local&status=pending&permissions=staff&role_ids[]=3&role_ids[]=-99"
            + "&invited_by=109302436954721001&username=carol&display_name=Carol%20B&by_domain=example.com"
            + "&email=carol%40example.com&ip=198.51.100.7&max_id=113600011122233345&limit=200");
        request.Header("Authorization").Should().Be("Bearer token");
        page.Items.Select(account => account.Username).Should().Equal("carol", "frank");
        page.Next.Should().Be(new Paging(MaxId: "109302436954722019"));
        page.Previous.Should().Be(new Paging(MinId: "113600011122233344"));
    }

    [Fact]
    public async Task Get_WithoutParameters_SendsNoQuery_AndReadsAPendingSignUpAndARemoteAccount() {
        handler.On(HttpMethod.Get, V2Uri).WithFixture("mastodon/admin-accounts.json");

        var page = await handler.CreateMastodonClient().Admin.Accounts.GetAsync(new AdminAccountParameters());

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(V2Uri);
        var pending = page.Items[0];
        pending.Domain.Should().BeNull();
        pending.Approved.Should().BeFalse();
        pending.Confirmed.Should().BeTrue();
        pending.InviteRequest.Should().Be("Bonjour, I run a bakery and post about bread.");
        pending.Locale.Should().Be("fr");
        pending.Role!.Id.Should().Be("-99");
        pending.Account.Acct.Should().Be("carol");

        var remote = page.Items[1];
        remote.Domain.Should().Be("spam.example.net");
        remote.Email.Should().BeNull();
        remote.Ip.Should().BeNull();
        remote.Ips.Should().BeEmpty();
        remote.Locale.Should().BeNull();
        remote.Role.Should().BeNull();
        remote.Confirmed.Should().BeNull();
        remote.Approved.Should().BeNull();
        remote.Disabled.Should().BeNull();
        remote.Silenced.Should().BeTrue();
        remote.Sensitized.Should().BeTrue();
        remote.Suspended.Should().BeFalse();
        remote.CreatedByApplicationId.Should().BeNull();
        remote.InvitedByAccountId.Should().BeNull();
    }

    [Fact]
    public async Task GetLegacy_SendsOnlyTheFlagsThatAreOn_AndTheStringsGiven_ToTheV1List() {
        handler.On(HttpMethod.Get, V1Uri).WithFixture("mastodon/admin-accounts.json");
        var parameters = new AdminLegacyAccountParameters {
            Local = true,
            Remote = false,
            Active = true,
            Pending = true,
            Disabled = true,
            Silenced = true,
            Suspended = true,
            Sensitized = true,
            Staff = true,
            Username = "carol",
            DisplayName = "Carol",
            ByDomain = "example.com",
            Email = "carol@example.com",
            Ip = "198.51.100.7",
        };

        var page = await handler.CreateMastodonClient().Admin.Accounts.GetLegacyAsync(
            parameters, new Paging(Limit: 50));

        var request = handler.Requests.Single();
        request.Uri.GetLeftPart(UriPartial.Path).Should().Be(V1Uri);
        request.Uri.Query.Should().Be(
            "?local=true&active=true&pending=true&disabled=true&silenced=true&suspended=true&sensitized=true"
            + "&staff=true&username=carol&display_name=Carol&by_domain=example.com&email=carol%40example.com"
            + "&ip=198.51.100.7&limit=50");
        page.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetLegacy_WithoutParameters_SendsNoQuery() {
        handler.On(HttpMethod.Get, V1Uri).WithBody("[]");

        var page = await handler.CreateMastodonClient().Admin.Accounts.GetLegacyAsync();

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(V1Uri);
        page.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetById_ReadsEveryMember() {
        handler.On(HttpMethod.Get, AccountUri).WithFixture("mastodon/admin-account.json");

        var account = await handler.CreateMastodonClient().Admin.Accounts.GetByIdAsync(AccountId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(AccountUri);
        account.Id.Should().Be(AccountId);
        account.Username.Should().Be("alice");
        account.Domain.Should().BeNull();
        account.CreatedAt.Should().Be(new DateTimeOffset(2022, 11, 7, 10, 12, 45, TimeSpan.Zero));
        account.Email.Should().Be("alice@example.com");
        account.Ip.Should().Be("192.0.2.15");
        account.Ips.Select(ip => ip.Ip).Should().Equal("192.0.2.15", "2001:db8::42");
        account.Ips[0].UsedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 18, 40, 11, TimeSpan.Zero));
        account.Locale.Should().Be("en");
        account.InviteRequest.Should().Be("I write about tea and trains and would like to join.");
        account.Role!.Name.Should().Be("Moderator");
        account.Role.Permissions.Should().Be("1308");
        account.Role.Highlighted.Should().BeTrue();
        account.Confirmed.Should().BeTrue();
        account.Approved.Should().BeTrue();
        account.Disabled.Should().BeFalse();
        account.Sensitized.Should().BeFalse();
        account.Silenced.Should().BeFalse();
        account.Suspended.Should().BeFalse();
        account.Account.Acct.Should().Be("alice");
        account.Account.StatusesCount.Should().Be(1235);
        account.CreatedByApplicationId.Should().Be("12");
        account.InvitedByAccountId.Should().Be("109302436954721001");
    }

    [Fact]
    public async Task GetById_ReadsTheShapesOfOlderServers_ARoleByName_AndAnIpAsAnObject() {
        handler.On(HttpMethod.Get, V1Uri + "/1").WithBody(
            """
            {
              "id": "1", "username": "alice", "domain": null, "email": "alice@example.com",
              "ip": {"ip": "192.0.2.15", "used_at": "2022-01-01T00:00:00.000Z"},
              "role": "moderator", "confirmed": true, "approved": true, "disabled": false,
              "silenced": false, "suspended": false, "account": {"id": "1", "username": "alice"}
            }
            """);

        var account = await handler.CreateMastodonClient().Admin.Accounts.GetByIdAsync("1");

        account.Ip.Should().Be("192.0.2.15");
        account.Role!.Name.Should().Be("moderator");
        account.Role.Id.Should().BeEmpty();
        account.Sensitized.Should().BeFalse();
        account.Ips.Should().BeEmpty();
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("enable")]
    [InlineData("unsilence")]
    [InlineData("unsuspend")]
    [InlineData("unsensitive")]
    public async Task EachChange_PostsToItsPath_WithNoBody_AndReadsTheAccount(string action) {
        var uri = $"{AccountUri}/{action}";
        handler.On(HttpMethod.Post, uri).WithFixture("mastodon/admin-account.json");
        var accounts = handler.CreateMastodonClient().Admin.Accounts;

        var account = await (action switch {
            "approve" => accounts.ApproveAsync(AccountId),
            "reject" => accounts.RejectAsync(AccountId),
            "enable" => accounts.EnableAsync(AccountId),
            "unsilence" => accounts.UnsilenceAsync(AccountId),
            "unsuspend" => accounts.UnsuspendAsync(AccountId),
            _ => accounts.UnsensitiveAsync(AccountId),
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        account.Id.Should().Be(AccountId);
    }

    [Fact]
    public async Task Delete_SendsADelete_AndReadsTheAccount() {
        handler.On(HttpMethod.Delete, AccountUri).WithFixture("mastodon/admin-account.json");

        var account = await handler.CreateMastodonClient().Admin.Accounts.DeleteAsync(AccountId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(AccountUri);
        request.Body.Should().BeNull();
        account.Username.Should().Be("alice");
    }

    [Fact]
    public async Task Act_PostsEveryMember_AsJson() {
        handler.On(HttpMethod.Post, AccountUri + "/action").WithBody("{}");

        await handler.CreateMastodonClient().Admin.Accounts.ActAsync(AccountId, new AdminAccountActionParameters {
            Type = AdminAccountAction.Suspend,
            ReportId = "48914",
            WarningPresetId = "4",
            Text = "Repeated spam after a warning.",
            SendEmailNotification = false,
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(AccountUri + "/action");
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {
              "type": "suspend",
              "report_id": "48914",
              "warning_preset_id": "4",
              "text": "Repeated spam after a warning.",
              "send_email_notification": false
            }
            """);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("sensitive")]
    [InlineData("disable")]
    [InlineData("silence")]
    [InlineData("suspend")]
    public async Task Act_SendsEachAction_AndNothingElseWhenNothingElseIsGiven(string type) {
        handler.On(HttpMethod.Post, AccountUri + "/action").WithBody("{}");
        var action = type switch {
            "none" => AdminAccountAction.None,
            "sensitive" => AdminAccountAction.Sensitive,
            "disable" => AdminAccountAction.Disable,
            "silence" => AdminAccountAction.Silence,
            _ => AdminAccountAction.Suspend,
        };

        await handler.CreateMastodonClient().Admin.Accounts.ActAsync(
            AccountId, new AdminAccountActionParameters { Type = action });

        action.Value.Should().Be(type);
        AssertJson(handler.Requests.Single().Body, $$"""{"type":"{{type}}"}""");
    }

    [Fact]
    public async Task Act_SendsAnActionTheLibraryDoesNotKnow_AsGiven() {
        handler.On(HttpMethod.Post, AccountUri + "/action").WithBody("{}");
        var action = new AdminAccountAction("quarantine");

        await handler.CreateMastodonClient().Admin.Accounts.ActAsync(
            AccountId, new AdminAccountActionParameters { Type = action });

        AssertJson(handler.Requests.Single().Body, """{"type":"quarantine"}""");
        action.Should().NotBe(AdminAccountAction.None);
        action.ToString().Should().Be("quarantine");
    }

    [Fact]
    public async Task Act_AnActionTheServerDoesNotKnow_IsAValidationError() {
        handler.On(HttpMethod.Post, AccountUri + "/action")
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Record invalid"}""");

        var act = () => handler.CreateMastodonClient().Admin.Accounts.ActAsync(
            AccountId, new AdminAccountActionParameters { Type = new AdminAccountAction("quarantine") });

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Fact]
    public async Task AUserWithoutTheRight_IsForbidden() {
        handler.On(HttpMethod.Get, V2Uri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");
        handler.On(HttpMethod.Post, AccountUri + "/approve")
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");
        var accounts = handler.CreateMastodonClient().Admin.Accounts;

        var list = () => accounts.GetAsync();
        var approve = () => accounts.ApproveAsync(AccountId);

        (await list.Should().ThrowAsync<MastodonForbiddenException>())
            .Which.Error.Should().Be("This action is not allowed");
        await approve.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Fact]
    public async Task AnAccountThatDoesNotExist_IsNotFound() {
        handler.On(HttpMethod.Get, V1Uri + "/404")
            .WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Admin.Accounts.GetByIdAsync("404");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task TheId_IsEscaped() {
        const string uri = V1Uri + "/a%2Fb/unsuspend";
        handler.On(HttpMethod.Post, uri).WithFixture("mastodon/admin-account.json");

        await handler.CreateMastodonClient().Admin.Accounts.UnsuspendAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task AnEmptyIdOrAnActionWithoutAType_IsRefused_BeforeAnythingIsSent() {
        var accounts = handler.CreateMastodonClient().Admin.Accounts;

        Func<Task>[] byId = [
            () => accounts.GetByIdAsync(string.Empty),
            () => accounts.ApproveAsync(null!),
            () => accounts.RejectAsync(string.Empty),
            () => accounts.DeleteAsync(string.Empty),
            () => accounts.EnableAsync(string.Empty),
            () => accounts.UnsilenceAsync(string.Empty),
            () => accounts.UnsuspendAsync(string.Empty),
            () => accounts.UnsensitiveAsync(string.Empty),
            () => accounts.ActAsync(string.Empty, new AdminAccountActionParameters { Type = AdminAccountAction.None }),
        ];

        foreach (var call in byId) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        }

        var noType = () => accounts.ActAsync(AccountId, new AdminAccountActionParameters { Type = default });
        var noParameters = () => accounts.ActAsync(AccountId, null!);

        (await noType.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        await noParameters.Should().ThrowAsync<ArgumentNullException>();
        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
