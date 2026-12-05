using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class AccountsApiTests {
    private const string VerifyCredentialsUri = "https://social.example.com/api/v1/accounts/verify_credentials";
    private const string AccountsUri = "https://social.example.com/api/v1/accounts";
    private const string AccountUri = AccountsUri + "/109302436954721982";
    private const string RelationshipJson = """{"id":"109302436954721982","following":true,"endorsed":true}""";

    private static readonly RegistrationParameters NewAccount = new() {
        Username = "dana",
        Email = "dana@example.com",
        Password = "correct horse battery",
        Agreement = true,
        Locale = "en",
    };

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task VerifyCredentials_SendsNoParameter_ByDefault() {
        handler.On(HttpMethod.Get, VerifyCredentialsUri).WithFixture("mastodon/credential-account.json");

        await handler.CreateMastodonClient().Accounts.VerifyCredentialsAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(VerifyCredentialsUri);
        request.Header("Authorization").Should().Be("Bearer token");
    }

    [Fact]
    public async Task VerifyCredentials_AllowingNonfunctional_SendsTheParameter() {
        handler.On(HttpMethod.Get, VerifyCredentialsUri).WithFixture("mastodon/credential-account-pending.json");

        await handler.CreateMastodonClient().Accounts.VerifyCredentialsAsync(allowNonfunctional: true);

        handler.Requests.Single().Uri.Query.Should().Be("?allow_nonfunctional=true");
    }

    [Fact]
    public async Task VerifyCredentials_ReadsTheAccount_ItsSourceRoleAndState() {
        handler.On(HttpMethod.Get, VerifyCredentialsUri).WithFixture("mastodon/credential-account.json");

        var account = await handler.CreateMastodonClient().Accounts.VerifyCredentialsAsync();

        account.Id.Should().Be("109302436954721982");
        account.Username.Should().Be("alice");
        account.DisplayName.Should().Be("Alice :wave:");
        account.Fields.Should().HaveCount(2);
        account.Roles.Should().ContainSingle().Which.Name.Should().Be("Moderator");

        var source = account.Source;
        source.Note.Should().Be("Writes about tea and trains.");
        source.Fields.Should().HaveCount(2);
        source.Fields[0].Value.Should().Be("https://alice.example.com");
        source.Fields[0].VerifiedAt.Should().Be(new DateTimeOffset(2026, 11, 2, 9, 15, 30, TimeSpan.Zero));
        source.Privacy.Should().Be(StatusVisibility.Unlisted);
        source.Sensitive.Should().BeTrue();
        source.SpoilerField.Should().BeFalse();
        source.Language.Should().Be("en");
        source.FollowRequestsCount.Should().Be(3);
        source.HideCollections.Should().BeFalse();
        source.Discoverable.Should().BeTrue();
        source.Indexable.Should().BeTrue();
        source.AttributionDomains.Should().Equal("alice.example.com", "example.org");
        source.QuotePolicy.Should().Be(QuoteApprovalPolicy.Followers);

        var role = account.Role!;
        role.Id.Should().Be("-99");
        role.Name.Should().BeEmpty();
        role.Permissions.Should().Be("65536");
        role.Color.Should().BeEmpty();
        role.Highlighted.Should().BeFalse();
        role.CollectionLimit.Should().Be(10);

        var state = account.State!;
        state.Functional.Should().BeTrue();
        state.Confirmed.Should().BeTrue();
        state.Approved.Should().BeTrue();
        state.Error.Should().BeNull();
        state.ErrorCode.Value.Should().BeNull();
    }

    [Fact]
    public async Task APendingAccount_SaysWhatTheUserMustDo() {
        handler.On(HttpMethod.Get, VerifyCredentialsUri).WithFixture("mastodon/credential-account-pending.json");

        var account = await handler.CreateMastodonClient().Accounts.VerifyCredentialsAsync(allowNonfunctional: true);

        var state = account.State!;
        state.Functional.Should().BeFalse();
        state.Confirmed.Should().BeFalse();
        state.Approved.Should().BeFalse();
        state.ErrorCode.Should().Be(AccountStateErrorCode.PendingConfirmation);
        state.Error.Should().Be("You need to confirm your e-mail address before you can continue.");
        account.Role!.CollectionLimit.Should().BeNull();
        account.Source.Discoverable.Should().BeNull();
    }

    [Fact]
    public async Task AnOlderServer_WithoutSourceRoleOrState_ReadsThemAsEmptyAndNull() {
        handler.On(HttpMethod.Get, VerifyCredentialsUri).WithBody("""{"id":"1","username":"alice","acct":"alice"}""");

        var account = await handler.CreateMastodonClient().Accounts.VerifyCredentialsAsync();

        account.Source.Should().NotBeNull();
        account.Source.Fields.Should().BeEmpty();
        account.Source.AttributionDomains.Should().BeEmpty();
        account.Source.Privacy.Value.Should().BeNull();
        account.Role.Should().BeNull();
        account.State.Should().BeNull();
    }

    [Fact]
    public async Task VerifyCredentials_WithARevokedToken_IsUnauthorized() {
        handler.On(HttpMethod.Get, VerifyCredentialsUri)
            .WithStatus(System.Net.HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token was revoked"}""");

        var act = () => handler.CreateMastodonClient().Accounts.VerifyCredentialsAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    [Fact]
    public async Task GetStatuses_WithoutParameters_SendsNoParameter() {
        const string uri = "https://social.example.com/api/v1/accounts/109302436954721982/statuses";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/timeline-public.json");

        var page = await handler.CreateMastodonClient().Accounts.GetStatusesAsync("109302436954721982");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        page.Items.Should().HaveCount(2);
        page.Items[0].Account.Username.Should().Be("alice");
        page.Next.Should().BeNull();
    }

    [Fact]
    public async Task GetStatuses_SendsEveryParameter_AndPaging() {
        const string uri = "https://social.example.com/api/v1/accounts/1/statuses";
        handler.On(HttpMethod.Get, uri)
            .WithFixture("mastodon/timeline-public.json")
            .WithHeader("Link", $"<{uri}?max_id=113597940000000001>; rel=\"next\"");
        var parameters = new AccountStatusesParameters {
            OnlyMedia = true,
            ExcludeReplies = true,
            ExcludeReblogs = true,
            Pinned = true,
            Tagged = "trains",
            ExcludeDirect = true,
        };

        var page = await handler.CreateMastodonClient().Accounts.GetStatusesAsync("1", parameters, Paging.Latest(40));

        handler.Requests.Single().Uri.Query.Should().Be(
            "?only_media=true&exclude_replies=true&exclude_reblogs=true&pinned=true&tagged=trains&exclude_direct=true"
            + "&limit=40");
        page.Next.Should().Be(new Paging(MaxId: "113597940000000001"));
    }

    [Fact]
    public async Task GetStatuses_WithFlagsOff_SendsNoParameter() {
        const string uri = "https://social.example.com/api/v1/accounts/1/statuses";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/timeline-public.json");

        await handler.CreateMastodonClient(accessToken: null).Accounts.GetStatusesAsync(
            "1", new AccountStatusesParameters { Tagged = "" });

        var request = handler.Requests.Single();
        request.Uri.Query.Should().BeEmpty();
        request.Header("Authorization").Should().BeNull();
    }

    [Fact]
    public async Task GetStatuses_ForASuspendedAccount_IsNotFound() {
        var act = () => handler.CreateMastodonClient().Accounts.GetStatusesAsync("404");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/404/statuses");
    }

    [Fact]
    public async Task GetStatuses_WithoutAnAccount_IsRefused() {
        var act = () => handler.CreateMastodonClient().Accounts.GetStatusesAsync("");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Theory]
    [InlineData("pending_confirmation")]
    [InlineData("pending_approval")]
    [InlineData("account_deleted")]
    [InlineData("account_suspended")]
    [InlineData("memorial")]
    [InlineData("login_disabled")]
    [InlineData("2fa_required")]
    public void EveryKnownErrorCode_HasItsStatic(string value) {
        AccountStateErrorCode[] known = [
            AccountStateErrorCode.PendingConfirmation, AccountStateErrorCode.PendingApproval,
            AccountStateErrorCode.AccountDeleted, AccountStateErrorCode.AccountSuspended, AccountStateErrorCode.Memorial,
            AccountStateErrorCode.LoginDisabled, AccountStateErrorCode.TwoFactorRequired,
        ];

        known.Should().Contain(new AccountStateErrorCode(value));
    }

    [Fact]
    public async Task Get_SendsItsPath_AndReadsTheAccount() {
        handler.On(HttpMethod.Get, AccountUri).WithFixture("mastodon/account.json");

        var account = await handler.CreateMastodonClient(accessToken: null).Accounts.GetAsync("109302436954721982");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(AccountUri);
        request.Header("Authorization").Should().BeNull();
        account.Username.Should().Be("alice");
    }

    [Fact]
    public async Task GetMany_SendsEveryId() {
        handler.On(HttpMethod.Get, AccountsUri).WithFixture("mastodon/accounts-list.json");

        var accounts = await handler.CreateMastodonClient().Accounts.GetManyAsync(["1", "2"]);

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts");
        request.Uri.Query.Should().Be("?id[]=1&id[]=2");
        accounts.Select(account => account.Username).Should().Equal("bob", "carol");
    }

    [Fact]
    public async Task TheMethodsForSeveralAccounts_WithNoId_SendNothing() {
        var accounts = handler.CreateMastodonClient().Accounts;

        (await accounts.GetManyAsync([])).Should().BeEmpty();
        (await accounts.GetRelationshipsAsync([], withSuspended: true)).Should().BeEmpty();
        (await accounts.GetFamiliarFollowersAsync([])).Should().BeEmpty();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Lookup_SendsTheHandle() {
        handler.On(HttpMethod.Get, AccountsUri + "/lookup").WithFixture("mastodon/account.json");

        var account = await handler.CreateMastodonClient().Accounts.LookupAsync("bob@example.org");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/lookup");
        request.Uri.Query.Should().Be("?acct=bob%40example.org");
        account.Id.Should().Be("109302436954721982");
    }

    [Fact]
    public async Task Lookup_OfAnUnknownHandle_IsNotFound() {
        var act = () => handler.CreateMastodonClient().Accounts.LookupAsync("nobody");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/lookup");
        request.Uri.Query.Should().Be("?acct=nobody");
    }

    [Fact]
    public async Task Search_SendsTheQueryAndEveryParameter() {
        handler.On(HttpMethod.Get, AccountsUri + "/search").WithFixture("mastodon/accounts-list.json");
        var parameters = new AccountSearchParameters { Resolve = true, Following = true, Limit = 5, Offset = 10 };

        var accounts = await handler.CreateMastodonClient().Accounts.SearchAsync("bob", parameters);

        handler.Requests.Single().Uri.Query.Should().Be("?q=bob&resolve=true&following=true&limit=5&offset=10");
        accounts.Should().HaveCount(2);
    }

    [Fact]
    public async Task Search_WithoutParameters_SendsTheQueryAlone() {
        handler.On(HttpMethod.Get, AccountsUri + "/search").WithFixture("mastodon/accounts-list.json");

        await handler.CreateMastodonClient().Accounts.SearchAsync("tea and trains");

        handler.Requests.Single().Uri.Query.Should().Be("?q=tea%20and%20trains");
    }

    [Fact]
    public async Task Search_WithAnEmptyQuery_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Accounts.SearchAsync("");

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("query");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetFollowers_SendsThePaging_AndReadsTheNextPage() {
        const string uri = AccountUri + "/followers";
        handler.On(HttpMethod.Get, uri)
            .WithFixture("mastodon/accounts-list.json")
            .WithHeader("Link", $"<{uri}?max_id=7730>; rel=\"next\", <{uri}?min_id=7790>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Accounts.GetFollowersAsync(
            "109302436954721982", Paging.Latest(80));

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/109302436954721982/followers");
        request.Uri.Query.Should().Be("?limit=80");
        page.Items.Should().HaveCount(2);
        page.Next.Should().Be(new Paging(MaxId: "7730"));
        page.Previous.Should().Be(new Paging(MinId: "7790"));
    }

    [Fact]
    public async Task GetFollowing_SendsItsPath() {
        handler.On(HttpMethod.Get, AccountUri + "/following").WithFixture("mastodon/accounts-list.json");

        var page = await handler.CreateMastodonClient().Accounts.GetFollowingAsync(
            "109302436954721982", new Paging(MaxId: "7730"));

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/109302436954721982/following");
        request.Uri.Query.Should().Be("?max_id=7730");
        page.Next.Should().BeNull();
    }

    [Fact]
    public async Task GetRelationships_SendsTheIds_AndReadsEveryField() {
        handler.On(HttpMethod.Get, AccountsUri + "/relationships").WithFixture("mastodon/relationships.json");

        var relationships = await handler.CreateMastodonClient().Accounts.GetRelationshipsAsync(
            ["109302436954721990", "109302436954721995"]);

        handler.Requests.Single().Uri.Query.Should().Be("?id[]=109302436954721990&id[]=109302436954721995");
        relationships.Should().HaveCount(2);

        var bob = relationships[0];
        bob.Id.Should().Be("109302436954721990");
        bob.Following.Should().BeTrue();
        bob.ShowingReblogs.Should().BeFalse();
        bob.Notifying.Should().BeTrue();
        bob.Languages.Should().Equal("en", "fr");
        bob.FollowedBy.Should().BeFalse();
        bob.Blocking.Should().BeFalse();
        bob.BlockedBy.Should().BeTrue();
        bob.Muting.Should().BeTrue();
        bob.MutingNotifications.Should().BeFalse();
        bob.MutingExpiresAt.Should().Be(new DateTimeOffset(2026, 12, 11, 9, 30, 0, TimeSpan.Zero));
        bob.Requested.Should().BeFalse();
        bob.RequestedBy.Should().BeFalse();
        bob.DomainBlocking.Should().BeFalse();
        bob.Endorsed.Should().BeTrue();
        bob.Note.Should().Be("Met at the tea festival.");

        var carol = relationships[1];
        carol.Languages.Should().BeEmpty();
        carol.MutingExpiresAt.Should().BeNull();
        carol.FollowedBy.Should().BeTrue();
        carol.Requested.Should().BeTrue();
        carol.RequestedBy.Should().BeTrue();
        carol.Note.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRelationships_WithSuspended_SendsTheFlag() {
        handler.On(HttpMethod.Get, AccountsUri + "/relationships").WithFixture("mastodon/relationships.json");

        await handler.CreateMastodonClient().Accounts.GetRelationshipsAsync(["1"], withSuspended: true);

        handler.Requests.Single().Uri.Query.Should().Be("?id[]=1&with_suspended=true");
    }

    [Fact]
    public async Task ARelationship_FromAnOlderServer_ReadsItsMissingFieldsAsEmpty() {
        handler.On(HttpMethod.Get, AccountsUri + "/relationships").WithBody("""[{"id":"1","following":true}]""");

        var relationship = (await handler.CreateMastodonClient().Accounts.GetRelationshipsAsync(["1"])).Single();

        relationship.Following.Should().BeTrue();
        relationship.Languages.Should().BeEmpty();
        relationship.Note.Should().BeEmpty();
        relationship.MutingExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task GetFamiliarFollowers_SendsTheIds_AndReadsTheAccounts() {
        handler.On(HttpMethod.Get, AccountsUri + "/familiar_followers").WithFixture("mastodon/familiar-followers.json");

        var familiar = await handler.CreateMastodonClient().Accounts.GetFamiliarFollowersAsync(
            ["109302436954721990", "109302436954721999"]);

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/familiar_followers");
        request.Uri.Query.Should().Be("?id[]=109302436954721990&id[]=109302436954721999");
        familiar.Should().HaveCount(2);
        familiar[0].Id.Should().Be("109302436954721990");
        familiar[0].Accounts.Should().ContainSingle().Which.Acct.Should().Be("carol@example.org");
        familiar[1].Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Follow_WithParameters_SendsThemAsJson() {
        handler.On(HttpMethod.Post, AccountUri + "/follow").WithBody(RelationshipJson);
        var parameters = new FollowParameters { Reblogs = false, Notify = true, Languages = ["en", "fr"] };

        var relationship = await handler.CreateMastodonClient().Accounts.FollowAsync("109302436954721982", parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(AccountUri + "/follow");
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"reblogs":false,"notify":true,"languages":["en","fr"]}""");
        relationship.Following.Should().BeTrue();
    }

    [Fact]
    public async Task Follow_WithOneParameter_LeavesTheOthersOut() {
        handler.On(HttpMethod.Post, AccountUri + "/follow").WithBody(RelationshipJson);

        await handler.CreateMastodonClient().Accounts.FollowAsync(
            "109302436954721982", new FollowParameters { Notify = true });

        AssertJson(handler.Requests.Single().Body, """{"notify":true}""");
    }

    [Fact]
    public async Task Follow_WithoutParameters_SendsNoBody() {
        handler.On(HttpMethod.Post, AccountUri + "/follow").WithBody(RelationshipJson);

        await handler.CreateMastodonClient().Accounts.FollowAsync("109302436954721982");

        handler.Requests.Single().Body.Should().BeNull();
    }

    [Fact]
    public async Task Follow_AnAccountThatBlocksTheUser_IsForbidden() {
        handler.On(HttpMethod.Post, AccountUri + "/follow")
            .WithStatus(System.Net.HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Accounts.FollowAsync("109302436954721982");

        await act.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Theory]
    [InlineData("unfollow")]
    [InlineData("remove_from_followers")]
    [InlineData("block")]
    [InlineData("unblock")]
    [InlineData("unmute")]
    public async Task EachRelationshipAction_PostsToItsPath_WithNoBody(string action) {
        handler.On(HttpMethod.Post, $"{AccountUri}/{action}").WithBody(RelationshipJson);
        var accounts = handler.CreateMastodonClient().Accounts;
        const string id = "109302436954721982";

        var relationship = action switch {
            "unfollow" => await accounts.UnfollowAsync(id),
            "remove_from_followers" => await accounts.RemoveFromFollowersAsync(id),
            "block" => await accounts.BlockAsync(id),
            "unblock" => await accounts.UnblockAsync(id),
            _ => await accounts.UnmuteAsync(id),
        };

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be($"{AccountUri}/{action}");
        request.Body.Should().BeNull();
        relationship.Id.Should().Be(id);
    }

    [Fact]
    public async Task Mute_ByDefault_MutesNotificationsToo_AndForGood() {
        handler.On(HttpMethod.Post, AccountUri + "/mute").WithBody(RelationshipJson);

        await handler.CreateMastodonClient().Accounts.MuteAsync("109302436954721982");

        AssertJson(handler.Requests.Single().Body, """{"notifications":true}""");
    }

    [Fact]
    public async Task Mute_WithADuration_SendsItInWholeSeconds() {
        handler.On(HttpMethod.Post, AccountUri + "/mute").WithBody(RelationshipJson);

        await handler.CreateMastodonClient().Accounts.MuteAsync(
            "109302436954721982", notifications: false, duration: TimeSpan.FromMinutes(30) + TimeSpan.FromMilliseconds(750));

        AssertJson(handler.Requests.Single().Body, """{"notifications":false,"duration":1800}""");
    }

    [Fact]
    public async Task Mute_ForLessThanASecond_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Accounts.MuteAsync(
            "109302436954721982", duration: TimeSpan.FromMilliseconds(500));

        (await act.Should().ThrowAsync<ArgumentOutOfRangeException>()).Which.ParamName.Should().Be("duration");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task SetNote_SendsTheComment_AndReadsTheNote() {
        handler.On(HttpMethod.Post, AccountUri + "/note")
            .WithBody("""{"id":"109302436954721982","note":"Lends good books."}""");

        var relationship = await handler.CreateMastodonClient().Accounts.SetNoteAsync(
            "109302436954721982", "Lends good books.");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        AssertJson(request.Body, """{"comment":"Lends good books."}""");
        relationship.Note.Should().Be("Lends good books.");
    }

    [Fact]
    public async Task SetNote_WithAnEmptyComment_ClearsIt() {
        handler.On(HttpMethod.Post, AccountUri + "/note").WithBody(RelationshipJson);

        await handler.CreateMastodonClient().Accounts.SetNoteAsync("109302436954721982", "");

        AssertJson(handler.Requests.Single().Body, """{"comment":""}""");
    }

    [Theory]
    [InlineData("4.4.0", "endorse")]
    [InlineData("5.0.0", "endorse")]
    [InlineData("4.3.2", "pin")]
    public async Task Endorse_OnMastodon_ChoosesTheEndpointByVersion(string version, string action) {
        handler.On(HttpMethod.Post, $"{AccountUri}/{action}").WithBody(RelationshipJson);

        var relationship = await CreateClientFor(ServerSoftware.Mastodon, version).Accounts.EndorseAsync(
            "109302436954721982");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be($"{AccountUri}/{action}");
        relationship.Endorsed.Should().BeTrue();
    }

    [Theory]
    [InlineData("4.4.0", "unendorse")]
    [InlineData("4.3.2", "unpin")]
    public async Task Unendorse_OnMastodon_ChoosesTheEndpointByVersion(string version, string action) {
        handler.On(HttpMethod.Post, $"{AccountUri}/{action}").WithBody(RelationshipJson);

        await CreateClientFor(ServerSoftware.Mastodon, version).Accounts.UnendorseAsync("109302436954721982");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be($"{AccountUri}/{action}");
    }

    [Fact]
    public async Task Endorse_OnAnotherServer_FallsBackToPin_WhenEndorseIsNotFound() {
        handler.On(HttpMethod.Post, AccountUri + "/pin").WithBody(RelationshipJson);

        var relationship = await CreateClientFor(new ServerSoftware("examplesoft"), "1.0.0").Accounts.EndorseAsync(
            "109302436954721982");

        handler.Requests.Select(request => request.Uri.AbsolutePath).Should().Equal(
            "/api/v1/accounts/109302436954721982/endorse", "/api/v1/accounts/109302436954721982/pin");
        relationship.Endorsed.Should().BeTrue();
    }

    [Fact]
    public async Task Unendorse_OnAnotherServer_FallsBackToUnpin_WhenUnendorseIsNotFound() {
        handler.On(HttpMethod.Post, AccountUri + "/unpin").WithBody(RelationshipJson);

        await CreateClientFor(new ServerSoftware("examplesoft"), "1.0.0").Accounts.UnendorseAsync("109302436954721982");

        handler.Requests.Select(request => request.Uri.AbsolutePath).Should().Equal(
            "/api/v1/accounts/109302436954721982/unendorse", "/api/v1/accounts/109302436954721982/unpin");
    }

    [Fact]
    public async Task Endorse_OnAnotherServer_WithEndorse_SendsOneRequest() {
        handler.On(HttpMethod.Post, AccountUri + "/endorse").WithBody(RelationshipJson);

        await CreateClientFor(new ServerSoftware("examplesoft"), "1.0.0").Accounts.EndorseAsync("109302436954721982");

        handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Endorse_OnAServerWithoutEndorse_UsesPin() {
        handler.On(HttpMethod.Post, AccountUri + "/pin").WithBody(RelationshipJson);

        await CreateClientFor(ServerSoftware.Akkoma, "3.20.1").Accounts.EndorseAsync("109302436954721982");

        handler.Requests.Should().ContainSingle().Which.Uri.AbsolutePath
            .Should().Be("/api/v1/accounts/109302436954721982/pin");
    }

    [Fact]
    public async Task Endorse_OnMastodon44_DoesNotFallBack_WhenTheAccountIsNotFound() {
        var act = () => CreateClientFor(ServerSoftware.Mastodon, "4.4.0").Accounts.EndorseAsync("404");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        handler.Requests.Should().ContainSingle().Which.Uri.AbsolutePath.Should().Be("/api/v1/accounts/404/endorse");
    }

    [Fact]
    public async Task Endorse_WhenTheServerCannotBeDetected_TriesEndorseFirst() {
        handler.On(HttpMethod.Post, AccountUri + "/endorse").WithBody(RelationshipJson);

        var relationship = await handler.CreateMastodonClient().Accounts.EndorseAsync("109302436954721982");

        relationship.Endorsed.Should().BeTrue();
        handler.Requests[^1].Uri.AbsolutePath.Should().Be("/api/v1/accounts/109302436954721982/endorse");
        handler.Requests.Should().NotContain(request => request.Uri.AbsolutePath.EndsWith("/pin", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetEndorsements_SendsItsPathAndPaging() {
        const string uri = AccountUri + "/endorsements";
        handler.On(HttpMethod.Get, uri)
            .WithFixture("mastodon/accounts-list.json")
            .WithHeader("Link", $"<{uri}?max_id=31>; rel=\"next\"");

        var page = await handler.CreateMastodonClient(accessToken: null).Accounts.GetEndorsementsAsync(
            "109302436954721982", Paging.Latest(10));

        var request = handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/api/v1/accounts/109302436954721982/endorsements");
        request.Uri.Query.Should().Be("?limit=10");
        page.Items.Should().HaveCount(2);
        page.Next.Should().Be(new Paging(MaxId: "31"));
    }

    [Fact]
    public async Task GetMyEndorsements_SendsItsPath_AndReadsTheOpaquePaging() {
        const string uri = "https://social.example.com/api/v1/endorsements";
        handler.On(HttpMethod.Get, uri)
            .WithFixture("mastodon/accounts-list.json")
            .WithHeader("Link", $"<{uri}?max_id=118>; rel=\"next\", <{uri}?since_id=140>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Accounts.GetMyEndorsementsAsync();

        var request = handler.Requests.Single();
        request.Uri.AbsoluteUri.Should().Be(uri);
        page.Items.Select(account => account.Username).Should().Equal("bob", "carol");
        page.Next.Should().Be(new Paging(MaxId: "118"));
        page.Previous.Should().Be(new Paging(SinceId: "140"));
    }

    [Fact]
    public async Task GetFeaturedTags_ReadsTheCountFromAString_AndTheDateAlone() {
        handler.On(HttpMethod.Get, AccountUri + "/featured_tags").WithFixture("mastodon/featured-tags.json");

        var tags = await handler.CreateMastodonClient(accessToken: null).Accounts.GetFeaturedTagsAsync(
            "109302436954721982");

        handler.Requests.Single().Uri.AbsolutePath.Should().Be("/api/v1/accounts/109302436954721982/featured_tags");
        tags.Should().HaveCount(2);
        tags[0].Id.Should().Be("627");
        tags[0].Name.Should().Be("trains");
        tags[0].Url.Should().Be("https://example.com/@alice/tagged/trains");
        tags[0].StatusesCount.Should().Be(70);
        tags[0].LastStatusAt.Should().Be(new DateTimeOffset(2026, 11, 29, 0, 0, 0, TimeSpan.Zero));
        tags[1].StatusesCount.Should().Be(0);
        tags[1].LastStatusAt.Should().BeNull();
    }

    [Fact]
    public async Task GetListsContaining_ReadsTheLists() {
        handler.On(HttpMethod.Get, AccountUri + "/lists").WithFixture("mastodon/lists.json");

        var lists = await handler.CreateMastodonClient().Accounts.GetListsContainingAsync("109302436954721982");

        handler.Requests.Single().Uri.AbsolutePath.Should().Be("/api/v1/accounts/109302436954721982/lists");
        lists.Should().HaveCount(2);
        lists[0].Id.Should().Be("12249");
        lists[0].Title.Should().Be("Railway friends");
        lists[0].RepliesPolicy.Should().Be(ListRepliesPolicy.List);
        lists[0].Exclusive.Should().BeTrue();
        lists[1].RepliesPolicy.Should().Be(ListRepliesPolicy.Followed);
        lists[1].Exclusive.Should().BeFalse();
    }

    [Fact]
    public async Task AListFromAnOlderServer_HasNoRepliesPolicy_AndIsNotExclusive() {
        handler.On(HttpMethod.Get, AccountUri + "/lists").WithBody("""[{"id":"1","title":"Old"}]""");

        var list = (await handler.CreateMastodonClient().Accounts.GetListsContainingAsync("109302436954721982")).Single();

        list.RepliesPolicy.Value.Should().BeNull();
        list.Exclusive.Should().BeFalse();
    }

    [Fact]
    public async Task Register_SendsTheBody_WithTheAppToken_AndReadsTheUsersToken() {
        handler.On(HttpMethod.Post, AccountsUri).WithFixture("mastodon/token.json");

        var token = await handler.CreateMastodonClient(accessToken: "app-token").Accounts.RegisterAsync(NewAccount with {
            Reason = "I run the railway club.",
            DateOfBirth = new DateOnly(2000, 2, 29),
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(AccountsUri);
        request.Header("Authorization").Should().Be("Bearer app-token");
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {"username":"dana","email":"dana@example.com","password":"correct horse battery","agreement":true,
             "locale":"en","reason":"I run the railway club.","date_of_birth":"2000-02-29"}
            """);
        token.AccessToken.Should().Be("access-token-Qp93sD");
        token.Scope.Should().Be("read write push");
    }

    [Fact]
    public async Task Register_WithoutAReasonOrADateOfBirth_LeavesThemOut() {
        handler.On(HttpMethod.Post, AccountsUri).WithFixture("mastodon/token.json");

        await handler.CreateMastodonClient(accessToken: "app-token").Accounts.RegisterAsync(NewAccount);

        AssertJson(
            handler.Requests.Single().Body,
            """
            {"username":"dana","email":"dana@example.com","password":"correct horse battery","agreement":true,
             "locale":"en"}
            """);
    }

    [Fact]
    public async Task Register_WithATakenUserName_IsAValidationException_WithTheDetails() {
        handler.On(HttpMethod.Post, AccountsUri)
            .WithStatus(System.Net.HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-validation.json");

        var act = () => handler.CreateMastodonClient(accessToken: "app-token").Accounts.RegisterAsync(NewAccount);

        var exception = (await act.Should().ThrowAsync<MastodonValidationException>()).Which;
        exception.Details["username"].Should().ContainSingle().Which.Error.Should().Be("ERR_TAKEN");
        exception.Message.Should().NotContain("correct horse battery");
    }

    [Fact]
    public async Task ARegistrationResponseThatCannotBeRead_KeepsNoExcerptOfItsBody() {
        // A creation time as a string: the body holds the new user's token, which must not reach BodyExcerpt.
        handler.On(HttpMethod.Post, AccountsUri).WithBody(
            """{"access_token":"access-token-Qp93sD","token_type":"Bearer","scope":"read","created_at":"2026-12-03T12:00:00Z"}""");

        var act = () => handler.CreateMastodonClient(accessToken: "app-token").Accounts.RegisterAsync(NewAccount);

        var exception = (await act.Should().ThrowAsync<MastodonResponseException>()).Which;
        exception.BodyExcerpt.Should().BeEmpty();
        exception.Message.Should().NotContain("access-token-Qp93sD");
    }

    [Fact]
    public async Task Register_WithAnEmptyRequiredField_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient(accessToken: "app-token").Accounts.RegisterAsync(
            NewAccount with { Password = "" });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public void RegistrationParameters_ToString_LeavesThePasswordOut() {
        var text = NewAccount.ToString();

        text.Should().Contain("dana@example.com");
        text.Should().NotContain("correct horse battery");
    }

    [Fact]
    public async Task ResendConfirmationEmail_WithoutAnAddress_SendsNoBody() {
        const string uri = "https://social.example.com/api/v1/emails/confirmations";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await handler.CreateMastodonClient().Accounts.ResendConfirmationEmailAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task ResendConfirmationEmail_WithANewAddress_SendsIt() {
        handler.On(HttpMethod.Post, "https://social.example.com/api/v1/emails/confirmations").WithBody("{}");

        await handler.CreateMastodonClient().Accounts.ResendConfirmationEmailAsync("dana@example.org");

        AssertJson(handler.Requests.Single().Body, """{"email":"dana@example.org"}""");
    }

    [Fact]
    public async Task ResendConfirmationEmail_ForAConfirmedAddress_IsForbidden() {
        handler.On(HttpMethod.Post, "https://social.example.com/api/v1/emails/confirmations")
            .WithStatus(System.Net.HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This method is only available while the e-mail is awaiting confirmation"}""");

        var act = () => handler.CreateMastodonClient().Accounts.ResendConfirmationEmailAsync();

        await act.Should().ThrowAsync<MastodonForbiddenException>();
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeSending() {
        var accounts = handler.CreateMastodonClient().Accounts;
        Func<Task>[] calls = [
            () => accounts.GetAsync(""),
            () => accounts.GetFollowersAsync(""),
            () => accounts.GetFollowingAsync(""),
            () => accounts.FollowAsync(""),
            () => accounts.UnfollowAsync(""),
            () => accounts.RemoveFromFollowersAsync(""),
            () => accounts.BlockAsync(""),
            () => accounts.UnblockAsync(""),
            () => accounts.MuteAsync(""),
            () => accounts.UnmuteAsync(""),
            () => accounts.SetNoteAsync("", "note"),
            () => accounts.EndorseAsync(""),
            () => accounts.UnendorseAsync(""),
            () => accounts.GetEndorsementsAsync(""),
            () => accounts.GetFeaturedTagsAsync(""),
            () => accounts.GetListsContainingAsync(""),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("id");
        }

        handler.Requests.Should().BeEmpty();
    }

    private MastodonClient CreateClientFor(ServerSoftware software, string version) {
        ServerVersion.TryParse(version, out var parsed).Should().BeTrue();

        return handler.CreateMastodonClient(options: new MastodonClientOptions {
            Server = new ServerInfo {
                Software = software,
                Version = parsed,
                ApiBaseUri = new Uri("https://social.example.com/"),
            },
        });
    }

    private static void AssertJson(string? actual, string expected) =>
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected)).Should().BeTrue(actual);
}
