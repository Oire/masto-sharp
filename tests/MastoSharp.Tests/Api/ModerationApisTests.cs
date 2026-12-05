using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class ModerationApisTests {
    private const string Base = "https://social.example.com/api/v1";
    private const string FollowRequestsUri = Base + "/follow_requests";
    private const string BlocksUri = Base + "/blocks";
    private const string MutesUri = Base + "/mutes";
    private const string DomainBlocksUri = Base + "/domain_blocks";
    private const string ReportsUri = Base + "/reports";
    private const string AccountId = "109302436954722010";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task FollowRequests_Get_WithoutPaging_SendsNoParameter_AndReadsTheAccounts() {
        handler.On(HttpMethod.Get, FollowRequestsUri).WithFixture("mastodon/follow-requests.json");

        var page = await handler.CreateMastodonClient().FollowRequests.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(FollowRequestsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        page.Items.Select(account => account.Acct).Should().Equal("dave@example.org", "erin@example.net");
        page.Items[1].Locked.Should().BeTrue();
        page.Next.Should().BeNull();
        page.Previous.Should().BeNull();
    }

    [Fact]
    public async Task FollowRequests_Get_SendsItsPaging_AndReadsTheOpaqueIdsOfItsNeighbors() {
        handler.On(HttpMethod.Get, FollowRequestsUri)
            .WithFixture("mastodon/follow-requests.json")
            .WithHeader(
                "Link",
                $"<{FollowRequestsUri}?max_id=7301>; rel=\"next\", <{FollowRequestsUri}?min_id=7342>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().FollowRequests.GetAsync(Paging.Older("7343", 80));

        handler.Requests.Single().Uri.Query.Should().Be("?max_id=7343&limit=80");
        page.Next.Should().Be(new Paging(MaxId: "7301"));
        page.Previous.Should().Be(new Paging(MinId: "7342"));
    }

    [Fact]
    public async Task FollowRequests_Authorize_PostsToTheAccount_AndReadsTheRelationship() {
        const string uri = FollowRequestsUri + "/" + AccountId + "/authorize";
        handler.On(HttpMethod.Post, uri).WithBody($$"""{"id":"{{AccountId}}","followed_by":true}""");

        var relationship = await handler.CreateMastodonClient().FollowRequests.AuthorizeAsync(AccountId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        relationship.Id.Should().Be(AccountId);
        relationship.FollowedBy.Should().BeTrue();
    }

    [Fact]
    public async Task FollowRequests_Reject_PostsToTheAccount_AndReadsTheRelationship() {
        const string uri = FollowRequestsUri + "/" + AccountId + "/reject";
        handler.On(HttpMethod.Post, uri).WithBody($$"""{"id":"{{AccountId}}","followed_by":false}""");

        var relationship = await handler.CreateMastodonClient().FollowRequests.RejectAsync(AccountId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        relationship.FollowedBy.Should().BeFalse();
    }

    [Fact]
    public async Task FollowRequests_WithoutARequestWaiting_IsNotFound() {
        handler.On(HttpMethod.Post, FollowRequestsUri + "/1/authorize")
            .WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().FollowRequests.AuthorizeAsync("1");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task FollowRequests_EscapeTheAccountId_AndRefuseAnEmptyOne() {
        const string uri = FollowRequestsUri + "/a%2Fb/reject";
        handler.On(HttpMethod.Post, uri).WithBody("""{"id":"a/b"}""");
        var client = handler.CreateMastodonClient();

        await client.FollowRequests.RejectAsync("a/b");
        var authorize = () => client.FollowRequests.AuthorizeAsync(string.Empty);
        var reject = () => client.FollowRequests.RejectAsync(null!);

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
        (await authorize.Should().ThrowAsync<ArgumentException>()).WithParameterName("accountId");
        (await reject.Should().ThrowAsync<ArgumentException>()).WithParameterName("accountId");
        handler.Requests.Should().HaveCount(1);
    }

    [Fact]
    public async Task Blocks_Get_ReadsTheAccounts_AndTheOpaqueIdsOfItsNeighbors() {
        handler.On(HttpMethod.Get, BlocksUri)
            .WithFixture("mastodon/blocks.json")
            .WithHeader("Link", $"<{BlocksUri}?max_id=902>; rel=\"next\", <{BlocksUri}?min_id=917>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Blocks.GetAsync(Paging.Older("918", 40));

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.GetLeftPart(UriPartial.Path).Should().Be(BlocksUri);
        request.Uri.Query.Should().Be("?max_id=918&limit=40");
        page.Items.Should().ContainSingle().Which.Acct.Should().Be("frank@spam.example.net");
        page.Next.Should().Be(new Paging(MaxId: "902"));
        page.Previous.Should().Be(new Paging(MinId: "917"));
    }

    [Fact]
    public async Task Blocks_Get_WithNoBlock_IsEmpty() {
        handler.On(HttpMethod.Get, BlocksUri).WithBody("[]");

        var page = await handler.CreateMastodonClient().Blocks.GetAsync();

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(BlocksUri);
        page.Items.Should().BeEmpty();
        page.Next.Should().BeNull();
    }

    [Fact]
    public async Task Mutes_Get_ReadsTheAccounts_WithWhenEachMuteEnds() {
        handler.On(HttpMethod.Get, MutesUri)
            .WithFixture("mastodon/mutes.json")
            .WithHeader("Link", $"<{MutesUri}?max_id=3301>; rel=\"next\"");

        var page = await handler.CreateMastodonClient().Mutes.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(MutesUri);
        page.Items.Select(account => account.Username).Should().Equal("grace", "heidi");
        page.Items[0].MuteExpiresAt.Should().Be(new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero));
        page.Items[1].MuteExpiresAt.Should().BeNull();
        page.Next.Should().Be(new Paging(MaxId: "3301"));
    }

    [Fact]
    public async Task Mutes_Get_SendsItsPaging() {
        handler.On(HttpMethod.Get, MutesUri).WithBody("[]");

        await handler.CreateMastodonClient().Mutes.GetAsync(Paging.Newer("3302", 20));

        handler.Requests.Single().Uri.Query.Should().Be("?min_id=3302&limit=20");
    }

    [Fact]
    public async Task DomainBlocks_Get_ReadsTheDomains_AndTheOpaqueIdsOfItsNeighbors() {
        handler.On(HttpMethod.Get, DomainBlocksUri)
            .WithFixture("mastodon/user-domain-blocks.json")
            .WithHeader("Link", $"<{DomainBlocksUri}?max_id=51>; rel=\"next\", <{DomainBlocksUri}?min_id=52>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().DomainBlocks.GetAsync(Paging.Latest(200));

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.GetLeftPart(UriPartial.Path).Should().Be(DomainBlocksUri);
        request.Uri.Query.Should().Be("?limit=200");
        page.Items.Should().Equal("spam.example.net", "noisy.example.org");
        page.Next.Should().Be(new Paging(MaxId: "51"));
        page.Previous.Should().Be(new Paging(MinId: "52"));
    }

    [Fact]
    public async Task DomainBlocks_Block_PostsTheDomain_AsJson() {
        handler.On(HttpMethod.Post, DomainBlocksUri).WithBody("{}");

        await handler.CreateMastodonClient().DomainBlocks.BlockAsync("spam.example.net");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(DomainBlocksUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"domain":"spam.example.net"}""");
    }

    [Fact]
    public async Task DomainBlocks_Unblock_SendsADelete_WithTheDomain() {
        handler.On(HttpMethod.Delete, DomainBlocksUri).WithBody("{}");

        await handler.CreateMastodonClient().DomainBlocks.UnblockAsync("noisy.example.org");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(DomainBlocksUri);
        AssertJson(request.Body, """{"domain":"noisy.example.org"}""");
    }

    [Fact]
    public async Task DomainBlocks_ADomainTheServerRefuses_IsAValidationError() {
        handler.On(HttpMethod.Post, DomainBlocksUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: Domain is not a valid domain name"}""");

        var act = () => handler.CreateMastodonClient().DomainBlocks.BlockAsync("not a domain");

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task DomainBlocks_AnEmptyDomain_IsRefused_BeforeAnythingIsSent(string? domain) {
        var client = handler.CreateMastodonClient();

        var block = () => client.DomainBlocks.BlockAsync(domain!);
        var unblock = () => client.DomainBlocks.UnblockAsync(domain!);

        (await block.Should().ThrowAsync<ArgumentException>()).WithParameterName("domain");
        (await unblock.Should().ThrowAsync<ArgumentException>()).WithParameterName("domain");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Reports_Create_PostsEveryMember_AsJson_AndReadsTheReport() {
        handler.On(HttpMethod.Post, ReportsUri).WithFixture("mastodon/report.json");
        var parameters = new ReportParameters {
            AccountId = "109302436954722020",
            StatusIds = ["113571247890112233", "113571247890112240"],
            CollectionIds = ["7"],
            Comment = "Posts the same link over and over.",
            Forward = true,
            Category = ReportCategory.Violation,
            RuleIds = ["2", "5"],
        };

        var report = await handler.CreateMastodonClient().Reports.CreateAsync(parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(ReportsUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {
              "account_id": "109302436954722020",
              "status_ids": ["113571247890112233", "113571247890112240"],
              "collection_ids": ["7"],
              "comment": "Posts the same link over and over.",
              "forward": true,
              "category": "violation",
              "rule_ids": ["2", "5"]
            }
            """);
        report.Id.Should().Be("48914");
        report.ActionTaken.Should().BeFalse();
        report.ActionTakenAt.Should().BeNull();
        report.Category.Should().Be(ReportCategory.Violation);
        report.Forwarded.Should().BeTrue();
        report.StatusIds.Should().Equal("113571247890112233", "113571247890112240");
        report.CollectionIds.Should().BeEmpty();
        report.RuleIds.Should().Equal("2", "5");
        report.TargetAccount.Acct.Should().Be("frank@spam.example.net");
        report.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 21, 5, 123, TimeSpan.Zero));
    }

    [Fact]
    public async Task Reports_Create_WithAnAccountAlone_SendsNothingElse() {
        handler.On(HttpMethod.Post, ReportsUri).WithFixture("mastodon/report.json");

        await handler.CreateMastodonClient().Reports.CreateAsync(new ReportParameters {
            AccountId = "109302436954722020",
            StatusIds = [],
            RuleIds = [],
            Category = default(ReportCategory),
        });

        AssertJson(handler.Requests.Single().Body, """{"account_id":"109302436954722020"}""");
    }

    [Fact]
    public async Task Reports_Create_SendsACategoryTheLibraryDoesNotKnow_AsGiven_AndReadsOneBack() {
        handler.On(HttpMethod.Post, ReportsUri)
            .WithBody("""{"id":"48915","category":"impersonation","target_account":{"id":"1"}}""");

        var report = await handler.CreateMastodonClient().Reports.CreateAsync(
            new ReportParameters { AccountId = "1", Category = new ReportCategory("impersonation") });

        AssertJson(handler.Requests.Single().Body, """{"account_id":"1","category":"impersonation"}""");
        report.Category.Value.Should().Be("impersonation");
        report.Category.Should().NotBe(ReportCategory.Other);
    }

    [Fact]
    public async Task Reports_AViolationWithoutValidRules_IsAValidationError() {
        handler.On(HttpMethod.Post, ReportsUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: Rule ids does not reference valid rules"}""");

        var act = () => handler.CreateMastodonClient().Reports.CreateAsync(
            new ReportParameters { AccountId = "1", Category = ReportCategory.Violation });

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Fact]
    public async Task Reports_AnEmptyAccountOrId_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();

        Func<Task>[] calls = [
            () => client.Reports.CreateAsync(new ReportParameters { AccountId = string.Empty }),
            () => client.Reports.CreateAsync(new ReportParameters { AccountId = "1", StatusIds = ["2", ""] }),
            () => client.Reports.CreateAsync(new ReportParameters { AccountId = "1", CollectionIds = [null!] }),
            () => client.Reports.CreateAsync(new ReportParameters { AccountId = "1", RuleIds = [""] }),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("parameters");
        }

        var none = () => client.Reports.CreateAsync(null!);
        await none.Should().ThrowAsync<ArgumentNullException>();
        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
