using System.Text.Json.Nodes;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class ScheduledStatusesApiTests {
    private const string ScheduledUri = "https://social.example.com/api/v1/scheduled_statuses";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetAll_SendsItsPathAndPaging_AndReadsThePage() {
        handler.On(HttpMethod.Get, ScheduledUri)
            .WithFixture("mastodon/scheduled-statuses.json")
            .WithHeader("Link", $"<{ScheduledUri}?max_id=3224>; rel=\"next\", <{ScheduledUri}?min_id=3221>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().ScheduledStatuses.GetAsync(Paging.Latest(40));

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ScheduledUri + "?limit=40");
        page.Items.Select(scheduled => scheduled.Id).Should().Equal("3221", "3224");
        page.Next.Should().Be(new Paging(MaxId: "3224"));
        page.Previous.Should().Be(new Paging(MinId: "3221"));

        var withMedia = page.Items[1];
        withMedia.ScheduledAt.Should().Be(new DateTimeOffset(2026, 12, 6, 7, 30, 0, TimeSpan.Zero));
        withMedia.Params.MediaIds.Should().Equal("22345792");
        withMedia.Params.Visibility.Should().Be(StatusVisibility.Unlisted);
        var attachment = withMedia.MediaAttachments.Should().ContainSingle().Subject;
        attachment.Type.Should().Be(MediaType.Image);
        attachment.Description.Should().Be("A red train crossing a stone viaduct in morning mist");
        page.Items[0].Params.Poll.Should().BeNull();
        page.Items[0].MediaAttachments.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_SendsItsPath_AndReadsTheScheduledStatus() {
        handler.On(HttpMethod.Get, ScheduledUri + "/3221").WithFixture("mastodon/scheduled-status.json");

        var scheduled = await handler.CreateMastodonClient().ScheduledStatuses.GetByIdAsync("3221");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(ScheduledUri + "/3221");
        scheduled.Id.Should().Be("3221");
        scheduled.Params.Text.Should().Be("Which tea goes with a long train ride?");
    }

    [Fact]
    public async Task Reschedule_PutsTheTimeInUtc_AndReadsTheScheduledStatus() {
        var body = JsonNode.Parse(Fixture.Read("mastodon/scheduled-status.json"))!;
        body["scheduled_at"] = "2026-12-07T09:00:00.000Z";
        handler.On(HttpMethod.Put, ScheduledUri + "/3221").WithBody(body.ToJsonString());
        var at = new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.FromHours(2));

        var scheduled = await handler.CreateMastodonClient().ScheduledStatuses.RescheduleAsync("3221", at);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(ScheduledUri + "/3221");
        JsonNode.DeepEquals(
                JsonNode.Parse(request.Body!), JsonNode.Parse("""{"scheduled_at":"2026-12-07T09:00:00+00:00"}"""))
            .Should().BeTrue($"the body {request.Body} should hold the time in UTC");
        scheduled.ScheduledAt.Should().Be(at);
    }

    [Fact]
    public async Task Cancel_SendsADelete() {
        handler.On(HttpMethod.Delete, ScheduledUri + "/3221").WithBody("{}");

        await handler.CreateMastodonClient().ScheduledStatuses.CancelAsync("3221");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(ScheduledUri + "/3221");
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Cancel_OfAStatusAlreadyPosted_IsNotFound() {
        var act = () => handler.CreateMastodonClient().ScheduledStatuses.CancelAsync("3299");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsolutePath.Should().Be("/api/v1/scheduled_statuses/3299");
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeSending() {
        var scheduledStatuses = handler.CreateMastodonClient().ScheduledStatuses;

        Func<Task>[] calls = [
            () => scheduledStatuses.GetByIdAsync(""),
            () => scheduledStatuses.RescheduleAsync("", DateTimeOffset.UnixEpoch),
            () => scheduledStatuses.CancelAsync(""),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("id");
        }

        handler.Requests.Should().BeEmpty();
    }
}
