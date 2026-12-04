using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Admin;

public class AdminServerApisTests {
    private const string AdminUri = "https://social.example.com/api/v1/admin";
    private const string DomainBlocksUri = AdminUri + "/domain_blocks";
    private const string DomainAllowsUri = AdminUri + "/domain_allows";
    private const string EmailDomainBlocksUri = AdminUri + "/email_domain_blocks";
    private const string IpBlocksUri = AdminUri + "/ip_blocks";
    private const string CanonicalEmailBlocksUri = AdminUri + "/canonical_email_blocks";
    private const string TrendsUri = AdminUri + "/trends";
    private const string TagsUri = AdminUri + "/tags";

    private static readonly DateTimeOffset LatestDay = DateTimeOffset.FromUnixTimeSeconds(1796256000);

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task DomainBlocks_Get_SendsItsPaging_AndReadsThePage() {
        handler.On(HttpMethod.Get, DomainBlocksUri)
            .WithFixture("mastodon/admin-domain-blocks.json")
            .WithHeader(
                "Link", $"<{DomainBlocksUri}?max_id=7>; rel=\"next\", <{DomainBlocksUri}?min_id=12>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Admin.DomainBlocks.GetAsync(Paging.Older("13", 2));

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(DomainBlocksUri + "?max_id=13&limit=2");
        page.Next.Should().Be(new Paging(MaxId: "7"));
        page.Previous.Should().Be(new Paging(MinId: "12"));
        page.Items.Should().HaveCount(2);

        var suspended = page.Items[0];
        suspended.Id.Should().Be("12");
        suspended.Domain.Should().Be("spam.example.net");
        suspended.Digest.Should().HaveLength(64);
        suspended.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 1, 14, 30, 0, TimeSpan.Zero));
        suspended.Severity.Should().Be(DomainBlockSeverity.Suspend);
        suspended.RejectMedia.Should().BeTrue();
        suspended.RejectReports.Should().BeTrue();
        suspended.PrivateComment.Should().Be("Sends spam to every account here.");
        suspended.PublicComment.Should().Be("Spam");
        suspended.Obfuscate.Should().BeTrue();

        var noop = page.Items[1];
        noop.Severity.Should().Be(DomainBlockSeverity.Noop);
        noop.Digest.Should().BeNull();
        noop.RejectReports.Should().BeFalse();
        noop.PrivateComment.Should().BeNull();
        noop.PublicComment.Should().BeNull();
    }

    [Fact]
    public async Task DomainBlocks_GetById_ReadsTheBlock() {
        handler.On(HttpMethod.Get, DomainBlocksUri + "/12").WithBody(First("mastodon/admin-domain-blocks.json"));

        var block = await handler.CreateMastodonClient().Admin.DomainBlocks.GetByIdAsync("12");

        handler.Requests.Single().Method.Should().Be(HttpMethod.Get);
        block.Domain.Should().Be("spam.example.net");
    }

    [Fact]
    public async Task DomainBlocks_Create_PostsTheDomainAndEveryParameter_AsJson() {
        handler.On(HttpMethod.Post, DomainBlocksUri).WithBody(First("mastodon/admin-domain-blocks.json"));
        var parameters = new AdminDomainBlockParameters {
            Severity = DomainBlockSeverity.Suspend,
            RejectMedia = true,
            RejectReports = true,
            PrivateComment = "Sends spam to every account here.",
            PublicComment = "Spam",
            Obfuscate = true,
        };

        var block = await handler.CreateMastodonClient().Admin.DomainBlocks.CreateAsync("spam.example.net", parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(DomainBlocksUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(
            request.Body,
            """
            {"domain":"spam.example.net","severity":"suspend","reject_media":true,"reject_reports":true,
             "private_comment":"Sends spam to every account here.","public_comment":"Spam","obfuscate":true}
            """);
        block.Id.Should().Be("12");
    }

    [Fact]
    public async Task DomainBlocks_Create_WithTheDefaults_SendsOnlyTheDomain() {
        handler.On(HttpMethod.Post, DomainBlocksUri).WithBody(First("mastodon/admin-domain-blocks.json"));

        await handler.CreateMastodonClient().Admin.DomainBlocks.CreateAsync("spam.example.net");

        AssertJson(handler.Requests.Single().Body, """{"domain":"spam.example.net"}""");
    }

    [Fact]
    public async Task DomainBlocks_Update_PutsOnlyWhatIsGiven_WithoutTheDomain() {
        handler.On(HttpMethod.Put, DomainBlocksUri + "/7").WithBody(First("mastodon/admin-domain-blocks.json"));
        var blocks = handler.CreateMastodonClient().Admin.DomainBlocks;

        await blocks.UpdateAsync(
            "7", new AdminDomainBlockParameters { Severity = DomainBlockSeverity.Silence, PublicComment = "" });
        await blocks.UpdateAsync("7", new AdminDomainBlockParameters { Severity = default(DomainBlockSeverity) });

        handler.Requests[0].Method.Should().Be(HttpMethod.Put);
        AssertJson(handler.Requests[0].Body, """{"severity":"silence","public_comment":""}""");
        AssertJson(handler.Requests[1].Body, "{}");
    }

    [Fact]
    public async Task DomainBlocks_Create_ABlockThatIsCoveredAlready_IsAValidationError() {
        handler.On(HttpMethod.Post, DomainBlocksUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"You have already imposed stricter limits on spam.example.net."}""");

        var act = () => handler.CreateMastodonClient().Admin.DomainBlocks.CreateAsync("spam.example.net");

        (await act.Should().ThrowAsync<MastodonValidationException>())
            .Which.Error.Should().StartWith("You have already imposed stricter limits");
    }

    [Fact]
    public async Task DomainAllows_Get_GetById_Create_AndDelete() {
        handler.On(HttpMethod.Get, DomainAllowsUri).WithFixture("mastodon/admin-domain-allows.json");
        handler.On(HttpMethod.Get, DomainAllowsUri + "/3").WithBody(First("mastodon/admin-domain-allows.json"));
        handler.On(HttpMethod.Post, DomainAllowsUri).WithBody(First("mastodon/admin-domain-allows.json"));
        handler.On(HttpMethod.Delete, DomainAllowsUri + "/3").WithBody("{}");
        var allows = handler.CreateMastodonClient().Admin.DomainAllows;

        var page = await allows.GetAsync();
        var one = await allows.GetByIdAsync("3");
        var created = await allows.CreateAsync("example.org");
        await allows.DeleteAsync("3");

        page.Items.Select(allow => allow.Domain).Should().Equal("example.org", "friends.example.net");
        page.Items[1].CreatedAt.Should().Be(new DateTimeOffset(2026, 2, 2, 9, 0, 0, TimeSpan.Zero));
        one.Id.Should().Be("3");
        created.Domain.Should().Be("example.org");
        handler.Requests.Select(request => (request.Method, request.Uri.AbsoluteUri)).Should().Equal(
            (HttpMethod.Get, DomainAllowsUri),
            (HttpMethod.Get, DomainAllowsUri + "/3"),
            (HttpMethod.Post, DomainAllowsUri),
            (HttpMethod.Delete, DomainAllowsUri + "/3"));
        AssertJson(handler.Requests[2].Body, """{"domain":"example.org"}""");
        handler.Requests[3].Body.Should().BeNull();
    }

    [Fact]
    public async Task EmailDomainBlocks_Get_ReadsTheHistory_AndWhetherApprovalIsAllowed() {
        handler.On(HttpMethod.Get, EmailDomainBlocksUri).WithFixture("mastodon/admin-email-domain-blocks.json");

        var page = await handler.CreateMastodonClient().Admin.EmailDomainBlocks.GetAsync(Paging.Newer("9"));

        handler.Requests.Single().Uri.Query.Should().Be("?min_id=9");
        var block = page.Items[0];
        block.Id.Should().Be("21");
        block.Domain.Should().Be("throwaway.example.net");
        block.CreatedAt.Should().Be(new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero));
        block.AllowWithApproval.Should().BeTrue();
        block.History.Should().HaveCount(2);
        block.History[0].Day.Should().Be(LatestDay);
        block.History[0].Accounts.Should().Be(4);
        block.History[0].Uses.Should().Be(6);
        page.Items[1].AllowWithApproval.Should().BeFalse();
        page.Items[1].History.Should().BeEmpty();
    }

    [Fact]
    public async Task EmailDomainBlocks_Create_SendsApprovalOnlyWhenAsked_AndGetByIdAndDeleteUseTheId() {
        handler.On(HttpMethod.Post, EmailDomainBlocksUri).WithBody(First("mastodon/admin-email-domain-blocks.json"));
        handler.On(HttpMethod.Get, EmailDomainBlocksUri + "/21")
            .WithBody(First("mastodon/admin-email-domain-blocks.json"));
        handler.On(HttpMethod.Delete, EmailDomainBlocksUri + "/21").WithBody("{}");
        var blocks = handler.CreateMastodonClient().Admin.EmailDomainBlocks;

        var created = await blocks.CreateAsync("throwaway.example.net", allowWithApproval: true);
        await blocks.CreateAsync("throwaway.example.net");
        var one = await blocks.GetByIdAsync("21");
        await blocks.DeleteAsync("21");

        AssertJson(handler.Requests[0].Body, """{"domain":"throwaway.example.net","allow_with_approval":true}""");
        AssertJson(handler.Requests[1].Body, """{"domain":"throwaway.example.net"}""");
        created.AllowWithApproval.Should().BeTrue();
        one.Id.Should().Be("21");
        handler.Requests[3].Method.Should().Be(HttpMethod.Delete);
    }

    [Fact]
    public async Task IpBlocks_Get_ReadsEveryMember() {
        handler.On(HttpMethod.Get, IpBlocksUri).WithFixture("mastodon/admin-ip-blocks.json");
        handler.On(HttpMethod.Get, IpBlocksUri + "/5").WithBody(First("mastodon/admin-ip-blocks.json"));
        var blocks = handler.CreateMastodonClient().Admin.IpBlocks;

        var page = await blocks.GetAsync();
        var one = await blocks.GetByIdAsync("5");

        var block = page.Items[0];
        block.Id.Should().Be("5");
        block.Ip.Should().Be("192.0.2.0/24");
        block.Severity.Should().Be(AdminIpBlockSeverity.SignUpRequiresApproval);
        block.Comment.Should().Be("Sign-up spam from this range.");
        block.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 2, 16, 20, 0, TimeSpan.Zero));
        block.ExpiresAt.Should().Be(new DateTimeOffset(2027, 1, 1, 16, 20, 0, TimeSpan.Zero));
        page.Items[1].Severity.Should().Be(AdminIpBlockSeverity.NoAccess);
        page.Items[1].Comment.Should().BeEmpty();
        page.Items[1].ExpiresAt.Should().BeNull();
        one.Should().Be(block);
    }

    [Fact]
    public async Task IpBlocks_Create_PostsTheRange_TheSeverity_AndTheDuration_InSeconds() {
        handler.On(HttpMethod.Post, IpBlocksUri).WithBody(First("mastodon/admin-ip-blocks.json"));
        var blocks = handler.CreateMastodonClient().Admin.IpBlocks;

        await blocks.CreateAsync(
            "192.0.2.0/24", AdminIpBlockSeverity.SignUpRequiresApproval, "Sign-up spam from this range.",
            TimeSpan.FromDays(30.5));
        await blocks.CreateAsync("198.51.100.7", AdminIpBlockSeverity.SignUpBlock);
        await blocks.CreateAsync("198.51.100.8", new AdminIpBlockSeverity("sign_up_captcha"));

        AssertJson(
            handler.Requests[0].Body,
            """
            {"ip":"192.0.2.0/24","severity":"sign_up_requires_approval","comment":"Sign-up spam from this range.",
             "expires_in":2635200}
            """);
        AssertJson(handler.Requests[1].Body, """{"ip":"198.51.100.7","severity":"sign_up_block"}""");
        AssertJson(handler.Requests[2].Body, """{"ip":"198.51.100.8","severity":"sign_up_captcha"}""");
    }

    [Fact]
    public async Task IpBlocks_Update_PutsOnlyWhatIsGiven_AndDeleteSendsDelete() {
        handler.On(HttpMethod.Put, IpBlocksUri + "/5").WithBody(First("mastodon/admin-ip-blocks.json"));
        handler.On(HttpMethod.Delete, IpBlocksUri + "/5").WithBody("{}");
        var blocks = handler.CreateMastodonClient().Admin.IpBlocks;

        await blocks.UpdateAsync("5", new AdminIpBlockParameters { Severity = AdminIpBlockSeverity.NoAccess });
        await blocks.UpdateAsync(
            "5", new AdminIpBlockParameters { Ip = "192.0.2.0/25", Comment = "", ExpiresIn = TimeSpan.FromHours(1) });
        await blocks.DeleteAsync("5");

        handler.Requests[0].Method.Should().Be(HttpMethod.Put);
        AssertJson(handler.Requests[0].Body, """{"severity":"no_access"}""");
        AssertJson(handler.Requests[1].Body, """{"ip":"192.0.2.0/25","comment":"","expires_in":3600}""");
        handler.Requests[2].Method.Should().Be(HttpMethod.Delete);
        handler.Requests[2].Uri.AbsoluteUri.Should().Be(IpBlocksUri + "/5");
    }

    [Fact]
    public async Task IpBlocks_ARangeOrSeverityMissing_OrADurationUnderASecond_IsRefused_BeforeAnythingIsSent() {
        var blocks = handler.CreateMastodonClient().Admin.IpBlocks;

        (await FluentActions.Awaiting(() => blocks.CreateAsync("", AdminIpBlockSeverity.NoAccess))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("ip");
        (await FluentActions.Awaiting(() => blocks.CreateAsync("192.0.2.1", default))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("severity");
        (await FluentActions.Awaiting(
                () => blocks.CreateAsync(
                    "192.0.2.1", AdminIpBlockSeverity.NoAccess, expiresIn: TimeSpan.FromMilliseconds(500)))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("expiresIn");
        (await FluentActions.Awaiting(
                () => blocks.UpdateAsync("5", new AdminIpBlockParameters { ExpiresIn = TimeSpan.Zero }))
            .Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task CanonicalEmailBlocks_Get_GetById_AndTest() {
        handler.On(HttpMethod.Get, CanonicalEmailBlocksUri).WithFixture("mastodon/admin-canonical-email-blocks.json");
        handler.On(HttpMethod.Get, CanonicalEmailBlocksUri + "/4")
            .WithBody(First("mastodon/admin-canonical-email-blocks.json"));
        handler.On(HttpMethod.Post, CanonicalEmailBlocksUri + "/test")
            .WithFixture("mastodon/admin-canonical-email-blocks.json");
        var blocks = handler.CreateMastodonClient().Admin.CanonicalEmailBlocks;

        var page = await blocks.GetAsync();
        var one = await blocks.GetByIdAsync("4");
        var matches = await blocks.TestAsync("c.a.r.o.l+spam@example.com");

        page.Items.Select(block => block.Id).Should().Equal("4", "2");
        one.CanonicalEmailHash.Should().StartWith("3c1e8a5d").And.HaveLength(64);
        matches.Should().HaveCount(2);
        handler.Requests[2].Method.Should().Be(HttpMethod.Post);
        AssertJson(handler.Requests[2].Body, """{"email":"c.a.r.o.l+spam@example.com"}""");
    }

    [Fact]
    public async Task CanonicalEmailBlocks_CreateByAddressOrByHash_AndDelete() {
        handler.On(HttpMethod.Post, CanonicalEmailBlocksUri)
            .WithBody(First("mastodon/admin-canonical-email-blocks.json"));
        handler.On(HttpMethod.Delete, CanonicalEmailBlocksUri + "/4").WithBody("{}");
        var blocks = handler.CreateMastodonClient().Admin.CanonicalEmailBlocks;
        const string hash = "3c1e8a5d7b9f2e4a6c8e0b2d4f6a8c0e2b4d6f8a0c2e4b6d8f0a2c4e6b8d0f2a";

        var byAddress = await blocks.CreateAsync("carol@example.com");
        await blocks.CreateFromHashAsync(hash);
        await blocks.DeleteAsync("4");

        byAddress.Id.Should().Be("4");
        AssertJson(handler.Requests[0].Body, """{"email":"carol@example.com"}""");
        AssertJson(handler.Requests[1].Body, $$"""{"canonical_email_hash":"{{hash}}"}""");
        handler.Requests[2].Method.Should().Be(HttpMethod.Delete);
    }

    [Fact]
    public async Task Trends_GetLinks_SendsTheLimitAndOffset_AndReadsTheIdFromANumber() {
        handler.On(HttpMethod.Get, TrendsUri + "/links").WithFixture("mastodon/admin-trends-links.json");

        var links = await handler.CreateMastodonClient().Admin.Trends.GetLinksAsync(limit: 5, offset: 10);

        handler.Requests.Single().Uri.Query.Should().Be("?limit=5&offset=10");
        var link = links.Should().ContainSingle().Subject;
        link.Id.Should().Be("3021");
        link.RequiresReview.Should().BeTrue();
        link.Url.Should().Be("https://news.example.org/trains");
        link.Title.Should().Be("Night trains are back");
        link.History.Should().ContainSingle().Which.Uses.Should().Be(96);
    }

    [Fact]
    public async Task Trends_GetStatusesAndTags_ReadWhatModeratorsSee() {
        handler.On(HttpMethod.Get, TrendsUri + "/statuses").WithFixture("mastodon/admin-trends-statuses.json");
        handler.On(HttpMethod.Get, TrendsUri + "/tags").WithFixture("mastodon/admin-tags.json");
        var trends = handler.CreateMastodonClient().Admin.Trends;

        var statuses = await trends.GetStatusesAsync();
        var tags = await trends.GetTagsAsync(limit: 2);

        handler.Requests[0].Uri.Query.Should().BeEmpty();
        handler.Requests[1].Uri.Query.Should().Be("?limit=2");
        statuses.Select(status => status.RequiresReview).Should().Equal(true, false);
        statuses[0].Account.Username.Should().Be("bob");
        statuses[0].Content.Should().Contain("night train");
        tags.Select(tag => tag.RequiresReview).Should().Equal(false, true);
    }

    [Theory]
    [InlineData("links", "approve")]
    [InlineData("links", "reject")]
    [InlineData("statuses", "approve")]
    [InlineData("statuses", "reject")]
    [InlineData("tags", "approve")]
    [InlineData("tags", "reject")]
    [InlineData("links/publishers", "approve")]
    [InlineData("links/publishers", "reject")]
    public async Task Trends_EachReview_PostsToItsPath_WithNoBody_AndReadsTheItem(string kind, string action) {
        var uri = $"{TrendsUri}/{kind}/3021/{action}";
        var fixture = kind switch {
            "links" => "mastodon/admin-trends-links.json",
            "statuses" => "mastodon/admin-trends-statuses.json",
            "tags" => "mastodon/admin-tags.json",
            _ => "mastodon/admin-link-publishers.json",
        };
        handler.On(HttpMethod.Post, uri).WithBody(First(fixture));
        var trends = handler.CreateMastodonClient().Admin.Trends;

        var id = (kind, action) switch {
            ("links", "approve") => (await trends.ApproveLinkAsync("3021")).Id,
            ("links", _) => (await trends.RejectLinkAsync("3021")).Id,
            ("statuses", "approve") => (await trends.ApproveStatusAsync("3021")).Id,
            ("statuses", _) => (await trends.RejectStatusAsync("3021")).Id,
            ("tags", "approve") => (await trends.ApproveTagAsync("3021")).Id,
            ("tags", _) => (await trends.RejectTagAsync("3021")).Id,
            (_, "approve") => (await trends.ApproveLinkPublisherAsync("3021")).Id,
            _ => (await trends.RejectLinkPublisherAsync("3021")).Id,
        };

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Trends_GetLinkPublishers_ReadsThePage() {
        handler.On(HttpMethod.Get, TrendsUri + "/links/publishers").WithFixture("mastodon/admin-link-publishers.json");

        var page = await handler.CreateMastodonClient().Admin.Trends.GetLinkPublishersAsync(Paging.Older("90", 40));

        handler.Requests.Single().Uri.Query.Should().Be("?max_id=90&limit=40");
        var waiting = page.Items[0];
        waiting.Id.Should().Be("88");
        waiting.Domain.Should().Be("news.example.org");
        waiting.Trendable.Should().BeFalse();
        waiting.ReviewedAt.Should().BeNull();
        waiting.RequestedReviewAt.Should().Be(new DateTimeOffset(2026, 12, 4, 6, 30, 0, TimeSpan.Zero));
        waiting.RequiresReview.Should().BeTrue();
        page.Items[1].ReviewedAt.Should().Be(new DateTimeOffset(2026, 10, 11, 13, 0, 0, TimeSpan.Zero));
        page.Items[1].Trendable.Should().BeTrue();
    }

    [Fact]
    public async Task Tags_Get_ReadsEveryMember() {
        handler.On(HttpMethod.Get, TagsUri).WithFixture("mastodon/admin-tags.json");
        handler.On(HttpMethod.Get, TagsUri + "/411").WithBody(First("mastodon/admin-tags.json"));
        var tags = handler.CreateMastodonClient().Admin.Tags;

        var page = await tags.GetAsync(Paging.Older("1000"));
        var one = await tags.GetByIdAsync("411");

        handler.Requests[0].Uri.Query.Should().Be("?max_id=1000");
        var tag = page.Items[0];
        tag.Id.Should().Be("411");
        tag.Name.Should().Be("NightTrains");
        tag.Url.Should().Be("https://social.example.com/tags/nighttrains");
        tag.History[0].Day.Should().Be(LatestDay);
        tag.History[0].Uses.Should().Be(48);
        tag.Following.Should().BeFalse();
        tag.Featuring.Should().BeFalse();
        tag.Trendable.Should().BeTrue();
        tag.Usable.Should().BeTrue();
        tag.RequiresReview.Should().BeFalse();
        tag.Listable.Should().BeTrue();
        var waiting = page.Items[1];
        waiting.Trendable.Should().BeFalse();
        waiting.RequiresReview.Should().BeTrue();
        waiting.Following.Should().BeNull();
        waiting.Listable.Should().BeNull();
        one.Should().BeEquivalentTo(tag);
    }

    [Fact]
    public async Task Tags_Update_PutsOnlyWhatIsGiven() {
        handler.On(HttpMethod.Put, TagsUri + "/411").WithBody(First("mastodon/admin-tags.json"));
        var tags = handler.CreateMastodonClient().Admin.Tags;

        var tag = await tags.UpdateAsync(
            "411",
            new AdminTagParameters { DisplayName = "NightTrains", Listable = true, Trendable = true, Usable = true });
        await tags.UpdateAsync("411", new AdminTagParameters { Trendable = false });

        handler.Requests[0].Method.Should().Be(HttpMethod.Put);
        AssertJson(
            handler.Requests[0].Body,
            """{"display_name":"NightTrains","listable":true,"trendable":true,"usable":true}""");
        AssertJson(handler.Requests[1].Body, """{"trendable":false}""");
        tag.Name.Should().Be("NightTrains");
    }

    [Fact]
    public async Task ServerChecks_Get_ReadsEachCheck_AndKeepsUnknownValues() {
        const string uri = "https://social.example.com/api/v2/admin/server_checks";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/admin-server-checks.json");

        var checks = await handler.CreateMastodonClient().Admin.ServerChecks.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        checks.Select(check => check.Key).Should().Equal(
            AdminServerCheckKey.DatabaseSchema, AdminServerCheckKey.ElasticSearch, AdminServerCheckKey.Rules,
            new AdminServerCheckKey("relay_health"));

        var done = checks[0];
        done.Status.Should().Be(AdminServerCheckStatus.Ok);
        done.Severity.Should().Be(AdminServerCheckSeverity.Critical);
        done.Category.Should().Be(AdminServerCheckCategory.Completed);
        done.CheckedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero));
        done.Title.Should().Be("The database is up to date");
        done.Explanation.Should().BeNull();
        done.SetupUrl.Should().BeNull();

        var pending = checks[1];
        pending.Status.Should().Be(AdminServerCheckStatus.Pending);
        pending.Category.Should().Be(AdminServerCheckCategory.Suggestion);
        pending.Explanation.Should().StartWith("<p>");
        pending.SetupUrl.Should().Be("https://docs.example.org/admin/elasticsearch/");

        var ignored = checks[2];
        ignored.Ignored.Should().BeTrue();
        ignored.Category.Should().Be(AdminServerCheckCategory.Ignored);
        ignored.Status.Should().Be(AdminServerCheckStatus.Unprocessed);
        ignored.CheckedAt.Should().BeNull();

        var unknown = checks[3];
        unknown.Status.Value.Should().Be("stalled");
        unknown.Severity.Value.Should().Be("notice");
        unknown.Category.Value.Should().Be("notice");
        unknown.Status.Should().NotBe(AdminServerCheckStatus.Pending);
    }

    [Fact]
    public async Task AUserWithoutTheRight_IsForbidden() {
        handler.On(HttpMethod.Get, IpBlocksUri)
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Admin.IpBlocks.GetAsync();

        (await act.Should().ThrowAsync<MastodonForbiddenException>())
            .Which.Error.Should().Be("This action is not allowed");
    }

    [Fact]
    public async Task TheId_IsEscaped() {
        handler.On(HttpMethod.Delete, DomainBlocksUri + "/a%2Fb").WithBody("{}");
        handler.On(HttpMethod.Post, TrendsUri + "/tags/a%2Fb/approve").WithBody(First("mastodon/admin-tags.json"));
        var admin = handler.CreateMastodonClient().Admin;

        await admin.DomainBlocks.DeleteAsync("a/b");
        await admin.Trends.ApproveTagAsync("a/b");

        handler.Requests.Select(request => request.Uri.AbsoluteUri).Should().Equal(
            DomainBlocksUri + "/a%2Fb", TrendsUri + "/tags/a%2Fb/approve");
    }

    [Fact]
    public async Task AnEmptyIdOrValue_IsRefused_BeforeAnythingIsSent() {
        var admin = handler.CreateMastodonClient().Admin;

        Func<Task>[] byId = [
            () => admin.DomainBlocks.GetByIdAsync(""),
            () => admin.DomainBlocks.UpdateAsync("", new AdminDomainBlockParameters()),
            () => admin.DomainBlocks.DeleteAsync(""),
            () => admin.DomainAllows.GetByIdAsync(""),
            () => admin.DomainAllows.DeleteAsync(""),
            () => admin.EmailDomainBlocks.GetByIdAsync(""),
            () => admin.EmailDomainBlocks.DeleteAsync(""),
            () => admin.IpBlocks.GetByIdAsync(""),
            () => admin.IpBlocks.UpdateAsync(null!, new AdminIpBlockParameters()),
            () => admin.IpBlocks.DeleteAsync(""),
            () => admin.CanonicalEmailBlocks.GetByIdAsync(""),
            () => admin.CanonicalEmailBlocks.DeleteAsync(""),
            () => admin.Trends.ApproveLinkAsync(""),
            () => admin.Trends.RejectLinkAsync(""),
            () => admin.Trends.ApproveStatusAsync(""),
            () => admin.Trends.RejectStatusAsync(""),
            () => admin.Trends.ApproveTagAsync(""),
            () => admin.Trends.RejectTagAsync(""),
            () => admin.Trends.ApproveLinkPublisherAsync(""),
            () => admin.Trends.RejectLinkPublisherAsync(""),
            () => admin.Tags.GetByIdAsync(""),
            () => admin.Tags.UpdateAsync("", new AdminTagParameters()),
        ];

        foreach (var call in byId) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        }

        (await FluentActions.Awaiting(() => admin.DomainBlocks.CreateAsync(""))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("domain");
        (await FluentActions.Awaiting(() => admin.DomainAllows.CreateAsync(""))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("domain");
        (await FluentActions.Awaiting(() => admin.EmailDomainBlocks.CreateAsync(""))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("domain");
        (await FluentActions.Awaiting(() => admin.CanonicalEmailBlocks.TestAsync(""))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("email");
        (await FluentActions.Awaiting(() => admin.CanonicalEmailBlocks.CreateAsync(""))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("email");
        (await FluentActions.Awaiting(() => admin.CanonicalEmailBlocks.CreateFromHashAsync(""))
            .Should().ThrowAsync<ArgumentException>()).WithParameterName("canonicalEmailHash");
        (await FluentActions.Awaiting(() => admin.DomainBlocks.UpdateAsync("7", null!))
            .Should().ThrowAsync<ArgumentNullException>()).WithParameterName("parameters");
        (await FluentActions.Awaiting(() => admin.Tags.UpdateAsync("411", null!))
            .Should().ThrowAsync<ArgumentNullException>()).WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    // The first entity of a list fixture, for a method that returns one.
    private static string First(string fixture) => JsonNode.Parse(Fixture.Read(fixture))!.AsArray()[0]!.ToJsonString();

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
