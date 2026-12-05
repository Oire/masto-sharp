using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class GroupedNotificationsApiTests {
    private const string Base = "https://social.example.com";
    private const string GroupedUri = Base + "/api/v2/notifications";
    private const string ReblogGroupKey = "reblog-113597841203456790-29372811";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_WithoutParameters_SendsNoParameter() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped.json");

        await handler.CreateMastodonClient().GroupedNotifications.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(GroupedUri);
        request.Header("Authorization").Should().Be("Bearer token");
    }

    [Fact]
    public async Task Get_SendsEveryParameter_AndPaging() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped.json");
        var parameters = new GroupedNotificationParameters {
            Types = [NotificationType.Reblog, NotificationType.Mention],
            ExcludeTypes = [NotificationType.AdminSignUp],
            GroupedTypes = [NotificationType.Favorite, NotificationType.Reblog],
            AccountId = "109302436954721990",
            ExpandAccounts = ExpandAccounts.PartialAvatars,
            IncludeFiltered = true,
            SupportedTypes = [NotificationType.Mention],
        };

        await handler.CreateMastodonClient().GroupedNotifications.GetAsync(parameters, Paging.Older("9000", 20));

        // The favorite type spells the word the British way on the wire; WireNames holds it.
        handler.Requests.Single().Uri.Query.Should().Be(
            "?types[]=reblog&types[]=mention&exclude_types[]=admin.sign_up"
            + $"&grouped_types[]={WireNames.FavoriteNotificationType}&grouped_types[]=reblog"
            + "&account_id=109302436954721990&expand_accounts=partial_avatars&include_filtered=true"
            + "&supported_types[]=mention&max_id=9000&limit=20");
    }

    [Fact]
    public async Task Get_WithFullAccounts_SendsTheirWireName() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped.json");

        await handler.CreateMastodonClient().GroupedNotifications.GetAsync(
            new GroupedNotificationParameters { ExpandAccounts = ExpandAccounts.Full });

        handler.Requests.Single().Uri.Query.Should().Be("?expand_accounts=full");
    }

    [Fact]
    public async Task Get_ReadsTheGroups_TheirAccountsAndStatuses() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped.json");

        var results = await handler.CreateMastodonClient().GroupedNotifications.GetAsync();

        results.Accounts.Select(account => account.Acct).Should().Equal(
            "bob@example.org", "carol@example.org", "dave");
        results.PartialAccounts.Should().BeEmpty();
        results.Statuses.Should().HaveCount(2);
        results.NotificationGroups.Should().HaveCount(4);

        var reblogs = results.NotificationGroups[0];
        reblogs.GroupKey.Should().Be(ReblogGroupKey);
        reblogs.NotificationsCount.Should().Be(3);
        reblogs.Type.Should().Be(NotificationType.Reblog);
        // A number in the fixture, as Mastodon 5.0 sends it (the live suite found it), read as a string.
        reblogs.MostRecentNotificationId.Should().Be("9015");
        reblogs.PageMinId.Should().Be("8990");
        reblogs.PageMaxId.Should().Be("9015");
        reblogs.LatestPageNotificationAt.Should().Be(new DateTimeOffset(2026, 12, 3, 15, 50, 0, TimeSpan.Zero));
        reblogs.SampleAccountIds.Should().Equal("109302436954721990", "109302436954722001", "109302436954722002");
        reblogs.StatusId.Should().Be("113597841203456790");

        var report = results.NotificationGroups[2];
        report.Type.Should().Be(NotificationType.AdminReport);
        report.Report!.Category.Should().Be(ReportCategory.Violation);
        report.StatusId.Should().BeNull();
        report.PageMinId.Should().BeNull();
        report.LatestPageNotificationAt.Should().BeNull();

        var collection = results.NotificationGroups[3];
        collection.Type.Should().Be(NotificationType.AddedToCollection);
        collection.Fallback!.Title.Should().Be("<p>Bob added you to a collection</p>");
    }

    [Fact]
    public async Task TheLookups_ResolveAGroupsAccountsAndStatus() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped.json");

        var results = await handler.CreateMastodonClient().GroupedNotifications.GetAsync();
        var reblogs = results.NotificationGroups[0];

        reblogs.SampleAccountIds.Select(id => results.FindAccount(id)?.Acct).Should().Equal(
            "bob@example.org", "carol@example.org", "dave");
        results.FindStatus(reblogs.StatusId)!.Content.Should().Be("<p>The night train leaves at nine.</p>");
        results.FindStatus(results.NotificationGroups[1].StatusId)!.Account.Acct.Should().Be("bob@example.org");
        results.FindStatus(results.NotificationGroups[2].StatusId).Should().BeNull();
        results.FindAccount("1").Should().BeNull();
        results.FindStatus("1").Should().BeNull();
    }

    [Fact]
    public async Task PartialAccounts_AreReadAndFound() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped-partial.json");

        var results = await handler.CreateMastodonClient().GroupedNotifications.GetAsync(
            new GroupedNotificationParameters { ExpandAccounts = ExpandAccounts.PartialAvatars });

        results.Accounts.Should().ContainSingle().Which.Acct.Should().Be("bob@example.org");
        results.PartialAccounts.Should().HaveCount(2);

        var ids = results.NotificationGroups.Single().SampleAccountIds;
        results.FindAccount(ids[0])!.Acct.Should().Be("bob@example.org");
        results.FindAccount(ids[1]).Should().BeNull();

        var carol = results.FindPartialAccount(ids[1]);
        carol.Should().NotBeNull();
        carol!.Acct.Should().Be("carol@example.org");
        carol.Url.Should().Be("https://example.org/@carol");
        carol.Avatar.Should().Be("https://example.org/avatars/carol.png");
        carol.AvatarStatic.Should().Be("https://example.org/avatars/carol.png");
        carol.AvatarDescription.Should().Be("A cat wearing a scarf");
        carol.Locked.Should().BeTrue();
        carol.Bot.Should().BeFalse();

        var dave = results.FindPartialAccount(ids[2]);
        dave!.AvatarStatic.Should().Be("https://example.com/avatars/dave-static.png");
        dave.AvatarDescription.Should().BeNull();
        dave.Bot.Should().BeTrue();
        results.FindPartialAccount(ids[0]).Should().BeNull();
    }

    [Fact]
    public async Task APage_ReadsItsNeighbors_FromTheLinkHeader() {
        handler.On(HttpMethod.Get, GroupedUri)
            .WithFixture("mastodon/notifications-grouped.json")
            .WithHeader(
                "Link",
                $"<{GroupedUri}?max_id=8990>; rel=\"next\", <{GroupedUri}?min_id=9017>; rel=\"prev\"");

        var results = await handler.CreateMastodonClient().GroupedNotifications.GetAsync();

        results.Next.Should().Be(new Paging(MaxId: "8990"));
        results.Previous.Should().Be(new Paging(MinId: "9017"));
    }

    [Fact]
    public async Task APage_WithoutALinkHeader_HasNoNeighbors() {
        handler.On(HttpMethod.Get, GroupedUri).WithFixture("mastodon/notifications-grouped.json");

        var results = await handler.CreateMastodonClient().GroupedNotifications.GetAsync();

        results.Next.Should().BeNull();
        results.Previous.Should().BeNull();
    }

    [Fact]
    public async Task Get_OnAServerWithoutGroupedNotifications_IsNotFound() {
        var act = () => handler.CreateMastodonClient().GroupedNotifications.GetAsync();

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v2/notifications");
    }

    [Fact]
    public void AFavoriteGroup_ReadsAsTheFavoriteType() {
        // A JSON fixture cannot hold the British spelling, so this bit of JSON is built from WireNames.
        var json = $$"""
            {"accounts":[],"statuses":[],"notification_groups":[{"group_key":"fav-1","notifications_count":2,
             "type":"{{WireNames.FavoriteNotificationType}}","most_recent_notification_id":"9001",
             "sample_account_ids":["1","2"],"status_id":"113597841203456790"}]}
            """;

        var results = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.GroupedNotificationsResults)!;

        results.NotificationGroups.Single().Type.Should().Be(NotificationType.Favorite);
    }

    [Fact]
    public void MissingLists_ReadAsEmpty() {
        var results = JsonSerializer.Deserialize(
            """{"accounts":null,"notification_groups":[{"group_key":"g","sample_account_ids":null}]}""",
            MastodonJsonContext.Default.GroupedNotificationsResults)!;

        results.Accounts.Should().BeEmpty();
        results.PartialAccounts.Should().BeEmpty();
        results.Statuses.Should().BeEmpty();
        results.NotificationGroups.Single().SampleAccountIds.Should().BeEmpty();
    }

    [Fact]
    public async Task GetGroup_EscapesTheKey_SendsSupportedTypes_AndReadsTheGroup() {
        const string uri = GroupedUri + "/reblog-1%3A2";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/notifications-grouped-partial.json");

        var results = await handler.CreateMastodonClient().GroupedNotifications.GetGroupAsync(
            "reblog-1:2", [NotificationType.Reblog]);

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri + "?supported_types[]=reblog");
        results.NotificationGroups.Single().GroupKey.Should().Be(ReblogGroupKey);
    }

    [Fact]
    public async Task GetGroup_WithoutAKey_IsRefused() {
        var act = () => handler.CreateMastodonClient().GroupedNotifications.GetGroupAsync(string.Empty);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task DismissGroup_PostsToTheGroupsDismissPath() {
        const string uri = GroupedUri + "/" + ReblogGroupKey + "/dismiss";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await handler.CreateMastodonClient().GroupedNotifications.DismissGroupAsync(ReblogGroupKey);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task DismissGroup_WithoutAKey_IsRefused() {
        var act = () => handler.CreateMastodonClient().GroupedNotifications.DismissGroupAsync(string.Empty);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetGroupAccounts_ReadsEveryAccount() {
        const string uri = GroupedUri + "/" + ReblogGroupKey + "/accounts";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureProperty("mastodon/notifications-grouped.json", "accounts"));

        var accounts = await handler.CreateMastodonClient().GroupedNotifications.GetGroupAccountsAsync(ReblogGroupKey);

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
        accounts.Select(account => account.Username).Should().Equal("bob", "carol", "dave");
    }

    [Fact]
    public async Task GetUnreadCount_WithoutParameters_ReadsTheCount() {
        const string uri = GroupedUri + "/unread_count";
        handler.On(HttpMethod.Get, uri).WithBody("""{"count":12}""");

        var count = await handler.CreateMastodonClient().GroupedNotifications.GetUnreadCountAsync();

        count.Should().Be(12);
        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task GetUnreadCount_SendsItsLimitFiltersAndGroupedTypes() {
        const string uri = GroupedUri + "/unread_count";
        handler.On(HttpMethod.Get, uri).WithBody("""{"count":3}""");
        var parameters = new GroupedUnreadCountParameters {
            Limit = 1000,
            Types = [NotificationType.Reblog],
            ExcludeTypes = [NotificationType.Mention],
            AccountId = "109302436954721990",
            GroupedTypes = [NotificationType.Reblog, NotificationType.Follow],
        };

        var count = await handler.CreateMastodonClient().GroupedNotifications.GetUnreadCountAsync(parameters);

        count.Should().Be(3);
        handler.Requests.Single().Uri.Query.Should().Be(
            "?limit=1000&types[]=reblog&exclude_types[]=mention&account_id=109302436954721990"
            + "&grouped_types[]=reblog&grouped_types[]=follow");
    }

    [Fact]
    public async Task Get_WithoutAToken_IsUnauthorized() {
        handler.On(HttpMethod.Get, GroupedUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).GroupedNotifications.GetAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    private static string FixtureProperty(string fixture, string property) {
        using var document = JsonDocument.Parse(Fixture.Read(fixture));

        return document.RootElement.GetProperty(property).GetRawText();
    }
}
