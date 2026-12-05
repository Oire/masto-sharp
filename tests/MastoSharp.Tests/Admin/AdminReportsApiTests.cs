using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Admin;

public class AdminReportsApiTests {
    private const string ReportsUri = "https://social.example.com/api/v1/admin/reports";
    private const string ReportId = "48914";
    private const string ReportUri = ReportsUri + "/" + ReportId;

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_SendsEveryFilter_AndItsPaging_AndReadsThePage() {
        handler.On(HttpMethod.Get, ReportsUri)
            .WithFixture("mastodon/admin-reports.json")
            .WithHeader(
                "Link", $"<{ReportsUri}?max_id=48912>; rel=\"next\", <{ReportsUri}?min_id=48914>; rel=\"prev\"");
        var parameters = new AdminReportParameters {
            Resolved = true,
            Unresolved = true,
            AccountId = "109302436954721500",
            TargetAccountId = "109302436954722020",
        };

        var page = await handler.CreateMastodonClient().Admin.Reports.GetAsync(parameters, Paging.Older("48915", 100));

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.GetLeftPart(UriPartial.Path).Should().Be(ReportsUri);
        request.Uri.Query.Should().Be(
            "?resolved=true&unresolved=true&account_id=109302436954721500&target_account_id=109302436954722020"
            + "&max_id=48915&limit=100");
        page.Items.Select(report => report.Id).Should().Equal("48914", "48913");
        page.Next.Should().Be(new Paging(MaxId: "48912"));
        page.Previous.Should().Be(new Paging(MinId: "48914"));

        var resolved = page.Items[1];
        resolved.ActionTaken.Should().BeTrue();
        resolved.ActionTakenAt.Should().Be(new DateTimeOffset(2026, 12, 3, 16, 0, 0, TimeSpan.Zero));
        resolved.Category.Should().Be(ReportCategory.Spam);
        resolved.Comment.Should().BeEmpty();
        resolved.AssignedAccount!.Username.Should().Be("alice");
        resolved.ActionTakenByAccount!.Role!.Name.Should().Be("Moderator");
        resolved.Statuses.Should().BeEmpty();
        resolved.Rules.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_WithTheDefaults_SendsNoQuery() {
        handler.On(HttpMethod.Get, ReportsUri).WithBody("[]");

        var reports = handler.CreateMastodonClient().Admin.Reports;
        await reports.GetAsync();
        await reports.GetAsync(new AdminReportParameters());

        handler.Requests.Select(request => request.Uri.AbsoluteUri).Should().Equal(ReportsUri, ReportsUri);
    }

    [Fact]
    public async Task GetById_ReadsEveryMember() {
        handler.On(HttpMethod.Get, ReportUri).WithFixture("mastodon/admin-report.json");

        var report = await handler.CreateMastodonClient().Admin.Reports.GetByIdAsync(ReportId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ReportUri);
        report.Id.Should().Be(ReportId);
        report.ActionTaken.Should().BeFalse();
        report.ActionTakenAt.Should().BeNull();
        report.Category.Should().Be(ReportCategory.Violation);
        report.Comment.Should().Be("Posts the same link over and over.");
        report.Forwarded.Should().BeTrue();
        report.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 21, 5, 123, TimeSpan.Zero));
        report.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 25, 0, TimeSpan.Zero));
        report.Account.Username.Should().Be("dave");
        report.Account.Email.Should().Be("dave@example.com");
        report.TargetAccount.Domain.Should().Be("spam.example.net");
        report.TargetAccount.Account.Acct.Should().Be("frank@spam.example.net");
        report.AssignedAccount.Should().BeNull();
        report.ActionTakenByAccount.Should().BeNull();
        var status = report.Statuses.Should().ContainSingle().Which;
        status.Id.Should().Be("113571247890112233");
        status.FavoritesCount.Should().Be(2);
        report.Rules.Select(rule => rule.Id).Should().Equal("2", "5");
        report.Rules[0].Text.Should().Be("No spam.");
    }

    [Fact]
    public async Task Update_PutsTheCategoryAndTheRuleIds_AsJson() {
        handler.On(HttpMethod.Put, ReportUri).WithFixture("mastodon/admin-report.json");

        var report = await handler.CreateMastodonClient().Admin.Reports.UpdateAsync(
            ReportId, ReportCategory.Violation, ["2", "5"]);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(ReportUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"category":"violation","rule_ids":["2","5"]}""");
        report.Category.Should().Be(ReportCategory.Violation);
    }

    [Fact]
    public async Task Update_SendsOnlyWhatIsGiven_AnEmptyRuleListIncluded_AndAnUnknownCategoryAsGiven() {
        handler.On(HttpMethod.Put, ReportUri).WithFixture("mastodon/admin-report.json");
        var reports = handler.CreateMastodonClient().Admin.Reports;

        await reports.UpdateAsync(ReportId, ReportCategory.Spam, []);
        await reports.UpdateAsync(ReportId, ruleIds: ["7"]);
        await reports.UpdateAsync(ReportId, new ReportCategory("impersonation"));
        await reports.UpdateAsync(ReportId, default(ReportCategory));

        var bodies = handler.Requests.Select(request => request.Body).ToList();
        AssertJson(bodies[0], """{"category":"spam","rule_ids":[]}""");
        AssertJson(bodies[1], """{"rule_ids":["7"]}""");
        AssertJson(bodies[2], """{"category":"impersonation"}""");
        AssertJson(bodies[3], "{}");
    }

    [Theory]
    [InlineData("assign_to_self")]
    [InlineData("unassign")]
    [InlineData("resolve")]
    [InlineData("reopen")]
    public async Task EachStateChange_PostsToItsPath_WithNoBody_AndReadsTheReport(string action) {
        var uri = $"{ReportUri}/{action}";
        handler.On(HttpMethod.Post, uri).WithFixture("mastodon/admin-report.json");
        var reports = handler.CreateMastodonClient().Admin.Reports;

        var report = await (action switch {
            "assign_to_self" => reports.AssignToSelfAsync(ReportId),
            "unassign" => reports.UnassignAsync(ReportId),
            "resolve" => reports.ResolveAsync(ReportId),
            _ => reports.ReopenAsync(ReportId),
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        report.Id.Should().Be(ReportId);
    }

    [Fact]
    public async Task AUserWithoutTheRight_IsForbidden() {
        handler.On(HttpMethod.Post, ReportUri + "/resolve")
            .WithStatus(HttpStatusCode.Forbidden)
            .WithBody("""{"error":"This action is not allowed"}""");

        var act = () => handler.CreateMastodonClient().Admin.Reports.ResolveAsync(ReportId);

        (await act.Should().ThrowAsync<MastodonForbiddenException>())
            .Which.Error.Should().Be("This action is not allowed");
    }

    [Fact]
    public async Task TheId_IsEscaped() {
        const string uri = ReportsUri + "/a%2Fb/reopen";
        handler.On(HttpMethod.Post, uri).WithFixture("mastodon/admin-report.json");

        await handler.CreateMastodonClient().Admin.Reports.ReopenAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task AnEmptyIdOrRuleId_IsRefused_BeforeAnythingIsSent() {
        var reports = handler.CreateMastodonClient().Admin.Reports;

        Func<Task>[] byId = [
            () => reports.GetByIdAsync(string.Empty),
            () => reports.UpdateAsync(null!, ReportCategory.Spam),
            () => reports.AssignToSelfAsync(string.Empty),
            () => reports.UnassignAsync(string.Empty),
            () => reports.ResolveAsync(string.Empty),
            () => reports.ReopenAsync(string.Empty),
        ];

        foreach (var call in byId) {
            (await call.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        }

        var emptyRule = () => reports.UpdateAsync(ReportId, ruleIds: ["2", ""]);
        (await emptyRule.Should().ThrowAsync<ArgumentException>()).WithParameterName("ruleIds");
        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
