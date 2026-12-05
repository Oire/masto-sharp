using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class NotificationsApiTests {
    private const string Base = "https://social.example.com";
    private const string NotificationsUri = Base + "/api/v1/notifications";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_WithoutParameters_SendsNoParameter() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");

        await handler.CreateMastodonClient().Notifications.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(NotificationsUri);
        request.Header("Authorization").Should().Be("Bearer token");
    }

    [Fact]
    public async Task Get_SendsItsArraysAndFilters_AndPaging() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");
        var parameters = new NotificationParameters {
            Types = [NotificationType.Mention, NotificationType.Favorite],
            ExcludeTypes = [NotificationType.Follow, new NotificationType("birthday_reminder")],
            AccountId = "109302436954721990",
            IncludeFiltered = true,
            SupportedTypes = [NotificationType.Mention, NotificationType.Status],
        };

        await handler.CreateMastodonClient().Notifications.GetAsync(parameters, Paging.Older("9002", 30));

        // The favorite type spells the word the British way on the wire; WireNames holds it.
        handler.Requests.Single().Uri.Query.Should().Be(
            $"?types[]=mention&types[]={WireNames.FavoriteNotificationType}"
            + "&exclude_types[]=follow&exclude_types[]=birthday_reminder"
            + "&account_id=109302436954721990&include_filtered=true"
            + "&supported_types[]=mention&supported_types[]=status&max_id=9002&limit=30");
    }

    [Fact]
    public async Task Get_WithEmptyListsAndNoFilter_SendsNoParameter() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");

        await handler.CreateMastodonClient().Notifications.GetAsync(new NotificationParameters { Types = [] });

        handler.Requests.Single().Uri.Query.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_ReadsEveryType_AndKeepsAnUnknownOne() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");

        var page = await handler.CreateMastodonClient().Notifications.GetAsync();

        page.Items.Select(notification => notification.Type).Should().Equal(
            NotificationType.Mention,
            NotificationType.Status,
            NotificationType.Reblog,
            NotificationType.Follow,
            NotificationType.FollowRequest,
            NotificationType.Poll,
            NotificationType.Update,
            NotificationType.AdminSignUp,
            NotificationType.AdminReport,
            NotificationType.SeveredRelationships,
            NotificationType.ModerationWarning,
            NotificationType.Quote,
            NotificationType.QuotedUpdate,
            NotificationType.AddedToCollection,
            NotificationType.CollectionUpdate,
            new NotificationType("birthday_reminder"));

        var mention = page.Items[0];
        mention.Id.Should().Be("9017");
        mention.GroupKey.Should().Be("ungrouped-9017");
        mention.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 16, 0, 0, TimeSpan.Zero));
        mention.Account.Acct.Should().Be("bob@example.org");
        mention.Status!.InReplyToId.Should().Be("113597841203456790");
        mention.Status.Mentions.Should().ContainSingle().Which.Acct.Should().Be("alice");

        page.Items[2].GroupKey.Should().Be("reblog-113597841203456790-29372811");
        page.Items[3].Status.Should().BeNull();

        var unknown = page.Items[^1];
        unknown.Type.Value.Should().Be("birthday_reminder");
        unknown.Account.Acct.Should().Be("carol@example.org");

        // Mastodon sends no emoji reactions: both fields are null on every notification.
        page.Items.Should().AllSatisfy(notification => {
            notification.Emoji.Should().BeNull();
            notification.EmojiUrl.Should().BeNull();
            notification.EmojiReaction.Should().BeNull();
        });
    }

    [Fact]
    public async Task AnAdminReport_CarriesTheReport_AndItsCategory() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");

        var page = await handler.CreateMastodonClient().Notifications.GetAsync();

        var report = page.Items.Single(notification => notification.Type == NotificationType.AdminReport).Report;
        report.Should().NotBeNull();
        report!.Id.Should().Be("48");
        report.Category.Should().Be(ReportCategory.Violation);
        report.ActionTaken.Should().BeFalse();
        report.ActionTakenAt.Should().BeNull();
        report.Comment.Should().Be("Posts the same link over and over.");
        report.Forwarded.Should().BeTrue();
        report.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 2, 9, 15, 0, TimeSpan.Zero));
        report.StatusIds.Should().Equal("113597841203456800");
        report.CollectionIds.Should().BeEmpty();
        report.RuleIds.Should().Equal("2", "5");
        report.TargetAccount.Acct.Should().Be("carol@example.org");
    }

    [Fact]
    public async Task TheModerationNotifications_CarryTheirEventAndWarning() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");

        var page = await handler.CreateMastodonClient().Notifications.GetAsync();

        var severance = page.Items.Single(item => item.Type == NotificationType.SeveredRelationships).Event;
        severance.Should().NotBeNull();
        severance!.Id.Should().Be("12");
        severance.Type.Should().Be(RelationshipSeveranceEventType.DomainBlock);
        severance.Purged.Should().BeFalse();
        severance.TargetName.Should().Be("spam.example.net");
        severance.FollowersCount.Should().Be(3);
        severance.FollowingCount.Should().Be(1);
        severance.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 1, 18, 0, 0, TimeSpan.Zero));

        var warning = page.Items.Single(item => item.Type == NotificationType.ModerationWarning).ModerationWarning;
        warning.Should().NotBeNull();
        warning!.Id.Should().Be("7");
        warning.Action.Should().Be(AccountWarningAction.MarkStatusesAsSensitive);
        warning.Text.Should().Be("Please mark photos of spiders sensitive.");
        warning.StatusIds.Should().Equal("113597841203456790");
        warning.TargetAccount.Acct.Should().Be("alice");
        warning.Appeal!.Text.Should().Be("They were drawings, not photos.");
        warning.Appeal.State.Should().Be(AppealState.Pending);
        warning.CreatedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task AFallback_IsRead() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("mastodon/notifications.json");

        var page = await handler.CreateMastodonClient().Notifications.GetAsync();

        var fallback = page.Items.Single(item => item.Type == NotificationType.AddedToCollection).Fallback;
        fallback.Should().NotBeNull();
        fallback!.Title.Should().Be("<p>Bob added you to a collection</p>");
        fallback.Summary.Should().Be("<p>Your app does not show this kind of notification yet.</p>");
        fallback.Details.Should().BeNull();
        page.Items.Single(item => item.Type == NotificationType.CollectionUpdate).Fallback.Should().BeNull();
    }

    [Fact]
    public void AFavoriteNotification_ReadsAsTheFavoriteType_AndWritesTheWireSpelling() {
        // A JSON fixture cannot hold the British spelling, so this bit of JSON is built from WireNames.
        var json = $$$"""
            {"id":"9001","type":"{{{WireNames.FavoriteNotificationType}}}","created_at":"2026-12-03T14:40:00Z",
             "account":{"id":"109302436954721990","username":"bob","acct":"bob@example.org"},
             "status":{"id":"113597841203456790","content":"<p>The night train leaves at nine.</p>"}}
            """;

        var notification = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.Notification)!;

        notification.Type.Should().Be(NotificationType.Favorite);
        notification.Status!.Id.Should().Be("113597841203456790");
        notification.GroupKey.Should().BeNull();

        using var written = JsonDocument.Parse(
            JsonSerializer.Serialize(notification, MastodonJsonContext.Default.Notification));
        written.RootElement.GetProperty("type").GetString().Should().Be(WireNames.FavoriteNotificationType);
    }

    [Fact]
    public async Task APage_ReadsItsNeighbors_FromTheLinkHeader() {
        handler.On(HttpMethod.Get, NotificationsUri)
            .WithFixture("mastodon/notifications.json")
            .WithHeader(
                "Link",
                $"<{NotificationsUri}?max_id=9002>; rel=\"next\", <{NotificationsUri}?min_id=9017>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Notifications.GetAsync();

        page.Next.Should().Be(new Paging(MaxId: "9002"));
        page.Previous.Should().Be(new Paging(MinId: "9017"));
    }

    [Fact]
    public async Task GetById_SendsTheIdAndSupportedTypes_AndReadsTheNotification() {
        const string uri = NotificationsUri + "/9004";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureItem("mastodon/notifications.json", 13));

        var notification = await CreateClientFor(ServerSoftware.Mastodon).Notifications.GetByIdAsync(
            "9004", [NotificationType.Mention, NotificationType.Reblog]);

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(
            uri + "?supported_types[]=mention&supported_types[]=reblog");
        notification.Type.Should().Be(NotificationType.AddedToCollection);
        notification.Fallback!.Title.Should().Be("<p>Bob added you to a collection</p>");
    }

    [Fact]
    public async Task GetById_WithoutSupportedTypes_SendsNoParameter() {
        const string uri = NotificationsUri + "/9017";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureItem("mastodon/notifications.json", 0));

        var notification = await CreateClientFor(ServerSoftware.Mastodon).Notifications.GetByIdAsync("9017");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
        notification.Type.Should().Be(NotificationType.Mention);
    }

    [Fact]
    public async Task GetById_ForAMissingNotification_IsNotFound() {
        var act = () => CreateClientFor(ServerSoftware.Mastodon).Notifications.GetByIdAsync("404");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/notifications/404");
    }

    [Fact]
    public async Task GetById_WithoutAnId_IsRefused() {
        var act = () => handler.CreateMastodonClient().Notifications.GetByIdAsync(string.Empty);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Dismiss_PostsToTheNotificationsDismissPath() {
        const string uri = NotificationsUri + "/9017/dismiss";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await CreateClientFor(ServerSoftware.Mastodon).Notifications.DismissAsync("9017");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task GetById_OnSharkey_UsesItsSingularPath() {
        const string uri = Base + "/api/v1/notification/9017";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureItem("mastodon/notifications.json", 0));

        var notification = await CreateClientFor(ServerSoftware.Sharkey).Notifications.GetByIdAsync("9017");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
        notification.Type.Should().Be(NotificationType.Mention);
    }

    [Fact]
    public async Task Dismiss_OnSharkey_UsesItsSingularPath() {
        const string uri = Base + "/api/v1/notification/9017/dismiss";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await CreateClientFor(ServerSoftware.Sharkey).Notifications.DismissAsync("9017");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task GetById_OnFirefish_UsesSharkeysSingularPath() {
        const string uri = Base + "/api/v1/notification/9017";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureItem("mastodon/notifications.json", 0));

        await CreateClientFor(ServerSoftware.Firefish).Notifications.GetByIdAsync("9017");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task Dismiss_OnFirefish_UsesSharkeysSingularPath() {
        const string uri = Base + "/api/v1/notification/9017/dismiss";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await CreateClientFor(ServerSoftware.Firefish).Notifications.DismissAsync("9017");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task GetById_OnAnotherServer_UsesThePluralPath() {
        const string uri = NotificationsUri + "/9017";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureItem("mastodon/notifications.json", 0));

        await CreateClientFor(ServerSoftware.Akkoma).Notifications.GetByIdAsync("9017");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task Dismiss_WithoutAnId_IsRefused() {
        var act = () => handler.CreateMastodonClient().Notifications.DismissAsync(string.Empty);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Clear_PostsToTheClearPath() {
        const string uri = NotificationsUri + "/clear";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await handler.CreateMastodonClient().Notifications.ClearAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task GetUnreadCount_WithoutParameters_ReadsTheCount() {
        const string uri = NotificationsUri + "/unread_count";
        handler.On(HttpMethod.Get, uri).WithBody("""{"count":42}""");

        var count = await handler.CreateMastodonClient().Notifications.GetUnreadCountAsync();

        count.Should().Be(42);
        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task GetUnreadCount_SendsItsLimitAndFilters() {
        const string uri = NotificationsUri + "/unread_count";
        handler.On(HttpMethod.Get, uri).WithBody("""{"count":7}""");
        var parameters = new UnreadCountParameters {
            Limit = 500,
            Types = [NotificationType.Mention],
            ExcludeTypes = [NotificationType.Follow, NotificationType.Reblog],
            AccountId = "109302436954721990",
        };

        var count = await handler.CreateMastodonClient().Notifications.GetUnreadCountAsync(parameters);

        count.Should().Be(7);
        handler.Requests.Single().Uri.Query.Should().Be(
            "?limit=500&types[]=mention&exclude_types[]=follow&exclude_types[]=reblog&account_id=109302436954721990");
    }

    [Fact]
    public async Task GetUnreadCount_OnAServerWithoutIt_IsNotFound() {
        var act = () => handler.CreateMastodonClient().Notifications.GetUnreadCountAsync();

        await act.Should().ThrowAsync<MastodonNotFoundException>();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsolutePath.Should().Be("/api/v1/notifications/unread_count");
    }

    [Fact]
    public async Task Get_WithoutAToken_IsUnauthorized() {
        handler.On(HttpMethod.Get, NotificationsUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Notifications.GetAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    [Fact]
    public async Task GoToSocialNotifications_ParseWithTheirUlids_AndNoGroupKey() {
        handler.On(HttpMethod.Get, NotificationsUri).WithFixture("gotosocial/notifications.json");

        var page = await handler.CreateMastodonClient().Notifications.GetAsync();

        page.Items.Should().HaveCount(2);
        var reblog = page.Items[0];
        reblog.Id.Should().Be("01JEDVB1C2D3E4F5G6H7J8K9M0");
        reblog.Type.Should().Be(NotificationType.Reblog);
        reblog.GroupKey.Should().BeNull();
        reblog.Account.Acct.Should().Be("erin@gts.example.org");
        reblog.Status!.Id.Should().Be("01JEDV8Z0Q2W3E4R5T6Y7U8I9O");
        page.Items[1].Type.Should().Be(NotificationType.Follow);
        page.Items[1].Status.Should().BeNull();
    }

    [Fact]
    public void AnAkkomaEmojiReaction_ReadsAsTheirType_WithTheUnicodeEmoji() {
        var notification = ReadFixture("akkoma/notification-emoji-reaction.json");

        notification.Type.Should().Be(NotificationType.PleromaEmojiReaction);
        notification.Type.Value.Should().Be("pleroma:emoji_reaction");
        notification.Status!.Id.Should().Be("AdXF8sXQbVRh2CsJV2");
        notification.Status.Visibility.Value.Should().Be("local");
        notification.Account.Acct.Should().Be("gina@example.org");
        notification.Emoji.Should().Be("\U0001F345");
        notification.EmojiUrl.Should().BeNull();
        notification.EmojiReaction.Should().BeNull();
    }

    [Fact]
    public void APleromaEmojiReaction_ReadsTheCustomEmojisShortcodeAndImage() {
        var notification = ReadFixture("pleroma/notification-emoji-reaction-custom.json");

        notification.Type.Should().Be(NotificationType.PleromaEmojiReaction);
        notification.Status!.Id.Should().Be("AeQ5a6s7d8f9g0h1j2");
        notification.Emoji.Should().Be(":blobcat_soup:");
        notification.EmojiUrl.Should().Be("https://pleroma.example.org/emoji/blobcat_soup.png");
    }

    [Fact]
    public void AFedibirdEmojiReaction_ReadsTheEmojiFromItsReactionObject() {
        var notification = ReadFixture("fedibird/notification-emoji-reaction.json");

        notification.Type.Should().Be(NotificationType.EmojiReaction);
        notification.Type.Value.Should().Be("emoji_reaction");
        notification.Status!.Id.Should().Be("110000000000000100");
        notification.Account.Acct.Should().Be("kei@example.org");
        notification.Emoji.Should().Be("snowflake_party");
        notification.EmojiUrl.Should().Be(
            "https://fedibird.example.com/system/custom_emojis/images/original/snowflake_party.png");
        notification.EmojiReaction!.StaticUrl.Should().Be(
            "https://fedibird.example.com/system/custom_emojis/images/static/snowflake_party.png");
        notification.EmojiReaction.Domain.Should().BeNull();
    }

    [Fact]
    public async Task GetById_WhenTheServerCannotBeDetected_UsesThePluralPath() {
        // Only the notification route answers: every detection request is a 404.
        const string uri = NotificationsUri + "/9017";
        handler.On(HttpMethod.Get, uri).WithBody(FixtureItem("mastodon/notifications.json", 0));
        var logs = new CapturingLoggerProvider();
        var client = handler.CreateMastodonClient(options: new MastodonClientOptions { LoggerFactory = logs });

        var notification = await client.Notifications.GetByIdAsync("9017");

        handler.Requests[^1].Uri.AbsoluteUri.Should().Be(uri);
        notification.Type.Should().Be(NotificationType.Mention);
        client.Server.Should().BeNull();
        // The fallback is logged, as streaming's is.
        logs.Lines.Should()
            .ContainSingle(line => line.Contains("Warning: Could not detect the server", StringComparison.Ordinal))
            .Which.Should().Contain("Mastodon's path for a single notification");
    }

    [Fact]
    public async Task Dismiss_WhenTheServerCannotBeDetected_UsesThePluralPath() {
        const string uri = NotificationsUri + "/9017/dismiss";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await handler.CreateMastodonClient().Notifications.DismissAsync("9017");

        handler.Requests[^1].Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public void AnEmojiTheServerSentItself_WinsOverTheReactionObject() {
        const string json = """
            {"id":"1","type":"emoji_reaction","emoji":"❄","emoji_url":null,
             "emoji_reaction":{"name":"snowflake_party","url":"https://example.com/e.png"}}
            """;

        var notification = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.Notification)!;

        notification.Emoji.Should().Be("❄");
        notification.EmojiUrl.Should().Be("https://example.com/e.png");
    }

    private MastodonClient CreateClientFor(ServerSoftware software) =>
        handler.CreateMastodonClient(options: new MastodonClientOptions {
            Server = new ServerInfo {
                Software = software,
                SoftwareName = software.Value,
                ApiBaseUri = new Uri(Base + "/"),
            },
        });

    private static Notification ReadFixture(string fixture) =>
        JsonSerializer.Deserialize(Fixture.Read(fixture), MastodonJsonContext.Default.Notification)!;

    private static string FixtureItem(string fixture, int index) {
        using var document = JsonDocument.Parse(Fixture.Read(fixture));

        return document.RootElement[index].GetRawText();
    }
}
