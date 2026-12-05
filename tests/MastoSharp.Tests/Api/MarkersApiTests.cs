using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class MarkersApiTests {
    private const string Base = "https://social.example.com";
    private const string MarkersUri = Base + "/api/v1/markers";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_AsksForBothTimelines_ByDefault_AndReadsBoth() {
        handler.On(HttpMethod.Get, MarkersUri).WithFixture("mastodon/markers.json");

        var markers = await handler.CreateMastodonClient().Markers.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.Query.Should().Be("?timeline[]=home&timeline[]=notifications");
        request.Header("Authorization").Should().Be("Bearer token");

        markers.Home.Should().NotBeNull();
        markers.Home!.LastReadId.Should().Be("113598300000000003");
        markers.Home.Version.Should().Be(412);
        markers.Home.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 11, 12, 30, TimeSpan.Zero));
        markers.Notifications.Should().NotBeNull();
        markers.Notifications!.LastReadId.Should().Be("9017");
        markers.Notifications.Version.Should().Be(87);
        markers.Notifications.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 58, 2, TimeSpan.Zero));
    }

    [Fact]
    public async Task Get_ForTheHomeTimelineAlone_AsksForItAlone() {
        handler.On(HttpMethod.Get, MarkersUri).WithFixture("mastodon/markers-home.json");

        var markers = await handler.CreateMastodonClient().Markers.GetAsync(notifications: false);

        handler.Requests.Single().Uri.Query.Should().Be("?timeline[]=home");
        markers.Home!.LastReadId.Should().Be("113598300000000003");
        markers.Notifications.Should().BeNull();
    }

    [Fact]
    public async Task Get_ForTheNotificationsAlone_AsksForThemAlone() {
        handler.On(HttpMethod.Get, MarkersUri).WithBody("{}");

        var markers = await handler.CreateMastodonClient().Markers.GetAsync(home: false);

        handler.Requests.Single().Uri.Query.Should().Be("?timeline[]=notifications");
        // A user who never saved a marker gets an empty object.
        markers.Home.Should().BeNull();
        markers.Notifications.Should().BeNull();
    }

    [Fact]
    public async Task Get_ForNeitherTimeline_SendsNothing() {
        var markers = await handler.CreateMastodonClient().Markers.GetAsync(home: false, notifications: false);

        handler.Requests.Should().BeEmpty();
        markers.Home.Should().BeNull();
        markers.Notifications.Should().BeNull();
    }

    [Fact]
    public async Task Save_BothTimelines_SendsBothPositions_AndReadsTheSavedMarkers() {
        handler.On(HttpMethod.Post, MarkersUri).WithFixture("mastodon/markers.json");

        var markers = await handler.CreateMastodonClient().Markers.SaveAsync("113598300000000003", "9017");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(MarkersUri);
        AssertJson(request.Body, """
            {"home":{"last_read_id":"113598300000000003"},"notifications":{"last_read_id":"9017"}}
            """);
        markers.Home!.Version.Should().Be(412);
        markers.Notifications!.Version.Should().Be(87);
    }

    [Fact]
    public async Task Save_OneTimeline_LeavesTheOtherOut() {
        handler.On(HttpMethod.Post, MarkersUri).WithFixture("mastodon/markers-home.json");

        var markers = await handler.CreateMastodonClient().Markers.SaveAsync("113598300000000003", null);

        AssertJson(handler.Requests.Single().Body, """{"home":{"last_read_id":"113598300000000003"}}""");
        markers.Home!.LastReadId.Should().Be("113598300000000003");
        markers.Notifications.Should().BeNull();
    }

    [Fact]
    public async Task Save_TheNotificationsAlone_LeavesTheHomeTimelineOut() {
        handler.On(HttpMethod.Post, MarkersUri).WithBody(
            """{"notifications":{"last_read_id":"9017","version":88,"updated_at":"2026-12-04T11:20:00.000Z"}}""");

        var markers = await handler.CreateMastodonClient().Markers.SaveAsync(null, "9017");

        AssertJson(handler.Requests.Single().Body, """{"notifications":{"last_read_id":"9017"}}""");
        markers.Notifications!.Version.Should().Be(88);
    }

    [Fact]
    public async Task Save_AConflict_IsAMastodonConflictException() {
        handler.On(HttpMethod.Post, MarkersUri)
            .WithStatus(HttpStatusCode.Conflict)
            .WithFixture("mastodon/error-409.json");

        var act = () => handler.CreateMastodonClient().Markers.SaveAsync("113598300000000003", null);

        var exception = (await act.Should().ThrowAsync<MastodonConflictException>()).Which;
        exception.StatusCode.Should().Be(HttpStatusCode.Conflict);
        exception.Error.Should().Be("Conflict during update, please try again");
        exception.IsTransient.Should().BeFalse();
    }

    [Fact]
    public async Task Save_WithNothingToSave_IsRefused_BeforeAnythingIsSent() {
        var act = () => handler.CreateMastodonClient().Markers.SaveAsync(null, null);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Save_WithAnEmptyId_IsRefused_NamingIt() {
        var client = handler.CreateMastodonClient();

        var home = () => client.Markers.SaveAsync(string.Empty, "9017");
        var notifications = () => client.Markers.SaveAsync("113598300000000003", string.Empty);

        (await home.Should().ThrowAsync<ArgumentException>()).WithParameterName("homeLastReadId");
        (await notifications.Should().ThrowAsync<ArgumentException>()).WithParameterName("notificationsLastReadId");
        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
