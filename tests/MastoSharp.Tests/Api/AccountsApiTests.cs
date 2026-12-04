using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class AccountsApiTests {
    private const string VerifyCredentialsUri = "https://social.example.com/api/v1/accounts/verify_credentials";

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
}
