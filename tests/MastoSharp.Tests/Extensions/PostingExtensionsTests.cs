using System.Text.Json;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Extensions;

/// <summary>
/// The other servers' extensions to posting and to statuses: quotes sent as each server takes
/// them and read the same way from each, local-only and expiring posts, an interaction policy on
/// posting, the bubble timeline, and the fields of Akkoma's and Pleroma's <c>pleroma</c> objects.
/// </summary>
public class PostingExtensionsTests {
    private const string Base = "https://social.example.com";
    private const string StatusesUri = Base + "/api/v1/statuses";

    private readonly FakeHttpHandler handler = new();

    [Theory]
    [InlineData("akkoma", """{"status":"Look at this","quote_id":"Q1"}""")]
    [InlineData("pleroma", """{"status":"Look at this","quote_id":"Q1"}""")]
    [InlineData("mastodon", """{"status":"Look at this","quoted_status_id":"Q1"}""")]
    [InlineData("gotosocial", """{"status":"Look at this","quoted_status_id":"Q1"}""")]
    public async Task Post_AQuote_SendsTheNameTheServerTakes(string software, string body) {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");

        await CreateClientFor(software).Statuses.PostAsync(
            new PostStatusParameters { Text = "Look at this", QuotedStatusId = "Q1" });

        AssertJson(handler.Requests.Single().Body, body);
    }

    [Fact]
    public async Task Schedule_AQuote_OnAkkoma_SendsQuoteId() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/scheduled-status.json");

        await CreateClientFor("akkoma").Statuses.ScheduleAsync(
            new PostStatusParameters { Text = "Later", QuotedStatusId = "Q1" },
            new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero));

        AssertJson(handler.Requests.Single().Body, """
            {"status":"Later","quote_id":"Q1","scheduled_at":"2026-12-05T08:00:00+00:00"}
            """);
    }

    [Fact]
    public async Task Post_WithoutAQuote_DoesNotDetectTheServer() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");
        var client = handler.CreateMastodonClient();

        await client.Statuses.PostAsync(new PostStatusParameters { Text = "No quote here" });

        handler.Requests.Should().ContainSingle();
        client.Server.Should().BeNull();
    }

    [Fact]
    public async Task Post_LocalOnly_OnGlitchSoc_SendsLocalOnly() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-local-only-glitch.json");

        var status = await CreateClientFor("mastodon").Statuses.PostAsync(
            new PostStatusParameters { Text = "Only for this server", LocalOnly = true });

        AssertJson(handler.Requests.Single().Body, """{"status":"Only for this server","local_only":true}""");
        status.LocalOnly.Should().BeTrue();
        status.Visibility.Should().Be(StatusVisibility.Public);
    }

    [Fact]
    public async Task Post_LocalOnly_OnAkkoma_SendsTheLocalVisibility() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("akkoma/status.json");

        var status = await CreateClientFor("akkoma").Statuses.PostAsync(
            new PostStatusParameters { Text = "Only for this server", Visibility = StatusVisibility.Local });

        AssertJson(handler.Requests.Single().Body, """{"status":"Only for this server","visibility":"local"}""");
        status.Visibility.Should().Be(StatusVisibility.Local);
        status.LocalOnly.Should().BeTrue();
    }

    [Theory]
    [InlineData("mastodon/status.json", null)]
    [InlineData("gotosocial/status-interaction-policy.json", false)]
    [InlineData("mastodon/status-local-only-glitch.json", true)]
    [InlineData("pleroma/status.json", true)]
    [InlineData("pleroma/status-extensions.json", null)]
    public void LocalOnly_IsReadFromEitherForm(string fixture, bool? localOnly) =>
        ReadStatus(fixture).LocalOnly.Should().Be(localOnly);

    [Fact]
    public async Task Post_ThatExpires_SendsWholeSeconds() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("pleroma/status-extensions.json");

        var expiresIn = TimeSpan.FromDays(7) + TimeSpan.FromMilliseconds(600);

        var status = await CreateClientFor("pleroma").Statuses.PostAsync(
            new PostStatusParameters { Text = "Gone in a week", ExpiresIn = expiresIn });

        AssertJson(handler.Requests.Single().Body, """{"status":"Gone in a week","expires_in":604800}""");
        status.ExpiresAt.Should().Be(new DateTimeOffset(2026, 12, 11, 14, 22, 5, TimeSpan.Zero));
    }

    [Fact]
    public async Task Post_ThatExpiresInUnderASecond_IsRefused_BeforeAnyRequest() {
        var act = () => handler.CreateMastodonClient().Statuses.PostAsync(
            new PostStatusParameters { Text = "Gone", ExpiresIn = TimeSpan.FromMilliseconds(500) });

        (await act.Should().ThrowAsync<ArgumentOutOfRangeException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_WithAnInteractionPolicy_SendsItUnderBothNames() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("gotosocial/status-interaction-policy.json");
        var nobodyElse = new InteractionPolicyRule { AutomaticApproval = [InteractionPolicyValue.Author] };

        var status = await CreateClientFor("gotosocial").Statuses.PostAsync(new PostStatusParameters {
            Text = "Replies need my approval today.",
            InteractionPolicy = new InteractionPolicy {
                CanFavorite = nobodyElse,
                CanReply = new InteractionPolicyRule {
                    AutomaticApproval = [InteractionPolicyValue.Author],
                    ManualApproval = [InteractionPolicyValue.Public],
                },
                CanReblog = nobodyElse,
            },
        });

        var body = JsonNode.Parse(handler.Requests.Single().Body!)!;
        JsonNode.DeepEquals(body["interaction_policy"]!["can_reply"], JsonNode.Parse("""
            {"automatic_approval":["author"],"manual_approval":["public"],"always":["author"],"with_approval":["public"]}
            """)).Should().BeTrue();
        status.InteractionPolicy!.CanReply.ManualApproval.Should().HaveCount(4);
    }

    [Fact]
    public async Task GetBubble_SendsItsPath_AndThePaging() {
        handler.On(HttpMethod.Get, Base + "/api/v1/timelines/bubble").WithBody("[]");

        await handler.CreateMastodonClient().Timelines.GetBubbleAsync(new Paging { MaxId = "AdXF8sXQbVRh2CsJV2" });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.Query.Should().Be("?max_id=AdXF8sXQbVRh2CsJV2");
    }

    [Fact]
    public void AnAkkomaQuote_TheQuotedStatusItself_ReadsAsAnAcceptedQuote() {
        var quote = ReadStatus("akkoma/status-quote.json").Quote!;

        quote.State.Should().Be(QuoteState.Accepted);
        quote.State.IsDisplayable.Should().BeTrue();
        quote.QuotedStatusId.Should().Be("AdXF8sXQbVRh2CsJV3");
        quote.QuotedStatus!.Content.Should().Be("<p>The tomatoes are in.</p>");
    }

    [Fact]
    public void AnAkkomaQuote_ItsIdAlone_ReadsAsAQuoteTheUserMayNotSee() {
        var json = JsonNode.Parse(Fixture.Read("akkoma/status-quote.json"))!;
        json["quote"] = null;

        var quote = ReadStatus(json.ToJsonString(), isFixture: false).Quote!;

        quote.State.Should().Be(QuoteState.Unauthorized);
        quote.QuotedStatusId.Should().Be("AdXF8sXQbVRh2CsJV3");
        quote.QuotedStatus.Should().BeNull();
    }

    [Fact]
    public void APleromaQuote_InItsOwnObject_ReadsAsAnAcceptedQuote() {
        var quote = ReadStatus("pleroma/status-extensions.json").Quote!;

        quote.State.Should().Be(QuoteState.Accepted);
        quote.QuotedStatusId.Should().Be("AdXG9pQrStUvWxYz05");
        quote.QuotedStatus!.PlainTextContent.Should().Be("Chapter three is the best one.");
    }

    [Theory]
    [InlineData(false, "unauthorized")]
    [InlineData(true, "deleted")]
    public void APleromaQuote_ItsIdAlone_ReadsItsState(bool visible, string state) {
        var json = JsonNode.Parse(Fixture.Read("pleroma/status-extensions.json"))!;
        json["pleroma"]!["quote"] = null;
        json["pleroma"]!["quote_visible"] = visible;

        var quote = ReadStatus(json.ToJsonString(), isFixture: false).Quote!;

        quote.State.Value.Should().Be(state);
        quote.QuotedStatusId.Should().Be("AdXG9pQrStUvWxYz05");
    }

    [Fact]
    public void AMastodonQuote_WinsOverPleromasOwn() {
        var json = JsonNode.Parse(Fixture.Read("pleroma/status-extensions.json"))!;
        json["quote"] = JsonNode.Parse("""{"state":"pending","quoted_status_id":"M1"}""");

        var quote = ReadStatus(json.ToJsonString(), isFixture: false).Quote!;

        quote.State.Should().Be(QuoteState.Pending);
        quote.QuotedStatusId.Should().Be("M1");
    }

    [Fact]
    public void APleromaStatusWithoutAQuote_HasNone() => ReadStatus("pleroma/status.json").Quote.Should().BeNull();

    [Fact]
    public void AQuoteReadFromAnotherServer_IsWrittenInMastodonsForm_AndReadsBackTheSame() {
        var status = ReadStatus("pleroma/status-extensions.json");

        var written = JsonSerializer.Serialize(status, MastodonJsonContext.Default.Status);
        var again = ReadStatus(written, isFixture: false);

        JsonNode.Parse(written)!["quote"]!["state"]!.GetValue<string>().Should().Be("accepted");
        again.Quote!.QuotedStatusId.Should().Be("AdXG9pQrStUvWxYz05");
        again.Quote.QuotedStatus!.Id.Should().Be("AdXG9pQrStUvWxYz05");
    }

    [Fact]
    public void APleromaStatus_ReadsTheFieldsOfItsOwnObject() {
        var status = ReadStatus("pleroma/status-extensions.json");

        status.PlainTextContent.Should().Be("@frank Agreed, see you at seven.");
        status.PlainTextSpoilerText.Should().Be("Book club");
        status.ConversationId.Should().Be("41");
        status.DirectConversationId.Should().Be("17");
        status.InReplyToAccountAcct.Should().Be("frank");
        status.ParentVisible.Should().BeTrue();
        status.PinnedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 15, 0, 0, TimeSpan.Zero));
        status.ExpiresAt.Should().Be(new DateTimeOffset(2026, 12, 11, 14, 22, 5, TimeSpan.Zero));
    }

    [Fact]
    public void AnAkkomaStatus_WithNullsInItsOwnObject_ReadsThemAsNull() {
        var status = ReadStatus("akkoma/status.json");

        status.PlainTextContent.Should().Be("Only people on this server will see this one.");
        status.ConversationId.Should().Be("1234");
        status.DirectConversationId.Should().BeNull();
        status.ExpiresAt.Should().BeNull();
        status.PinnedAt.Should().BeNull();
        status.ParentVisible.Should().BeFalse();
    }

    [Fact]
    public void AnEmptyExpiryTime_ReadsAsNone() {
        var json = JsonNode.Parse(Fixture.Read("pleroma/status-extensions.json"))!;
        json["pleroma"]!["expires_at"] = "";

        ReadStatus(json.ToJsonString(), isFixture: false).ExpiresAt.Should().BeNull();
    }

    [Fact]
    public void AMastodonStatus_HasNoneOfTheOtherServersFields() {
        var status = ReadStatus("mastodon/status.json");

        status.PlainTextContent.Should().BeNull();
        status.ConversationId.Should().BeNull();
        status.InReplyToAccountAcct.Should().BeNull();
        status.ExpiresAt.Should().BeNull();
        status.Account.IsAdmin.Should().BeNull();
        status.Account.AcceptsChatMessages.Should().BeNull();
    }

    [Fact]
    public void APleromaAccount_ReadsTheFieldsOfItsOwnObject() {
        var account = ReadStatus("pleroma/status-extensions.json").Account;

        account.IsAdmin.Should().BeFalse();
        account.IsModerator.Should().BeTrue();
        account.AcceptsChatMessages.Should().BeTrue();
        account.BackgroundImage.Should().Be("https://pleroma.example.com/media/erin-background.png");
        account.Favicon.Should().Be("https://pleroma.example.com/favicon.png");
        account.UnreadNotificationsCount.Should().BeNull();
    }

    [Fact]
    public void TheUsersOwnPleromaAccount_ReadsItsUnreadCounts() {
        var json = JsonNode.Parse(Fixture.Read("pleroma/status-extensions.json"))!["account"]!;
        json["pleroma"]!["unread_conversation_count"] = 2;
        json["pleroma"]!["unread_notifications_count"] = 5;

        var account = JsonSerializer.Deserialize(json.ToJsonString(), MastodonJsonContext.Default.CredentialAccount)!;

        account.UnreadConversationCount.Should().Be(2);
        account.UnreadNotificationsCount.Should().Be(5);
        account.IsModerator.Should().BeTrue();
    }

    [Fact]
    public async Task PleromaMarkers_ReadTheirUnreadCount() {
        handler.On(HttpMethod.Get, Base + "/api/v1/markers").WithFixture("pleroma/markers.json");

        var markers = await handler.CreateMastodonClient().Markers.GetAsync();

        markers.Notifications!.UnreadCount.Should().Be(3);
        markers.Home!.UnreadCount.Should().Be(0);
    }

    [Fact]
    public async Task MastodonMarkers_HaveNoUnreadCount() {
        handler.On(HttpMethod.Get, Base + "/api/v1/markers").WithFixture("mastodon/markers.json");

        var markers = await handler.CreateMastodonClient().Markers.GetAsync();

        markers.Notifications!.UnreadCount.Should().BeNull();
    }

    private MastodonClient CreateClientFor(string software) =>
        handler.CreateMastodonClient(options: new MastodonClientOptions {
            Server = new ServerInfo {
                Software = ServerSoftware.FromName(software),
                SoftwareName = software,
                ApiBaseUri = new Uri(Base + "/"),
            },
        });

    private static Status ReadStatus(string fixtureOrJson, bool isFixture = true) =>
        JsonSerializer.Deserialize(
            isFixture ? Fixture.Read(fixtureOrJson) : fixtureOrJson, MastodonJsonContext.Default.Status)!;

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
