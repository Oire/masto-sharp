using Microsoft.Extensions.Logging;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Streaming;

public class StreamMessageParserTests {
    private readonly CapturingLoggerProvider logs = new();

    [Fact]
    public void AnUpdate_IsAStatusEvent() {
        var streamEvent = Parse("mastodon/stream-update.json").Should().BeOfType<StatusEvent>().Subject;

        streamEvent.Streams.Should().Equal("user");
        streamEvent.Status.Id.Should().Be("113598300000000001");
        streamEvent.Status.Account.Username.Should().Be("alice");
        streamEvent.Status.Content.Should().Be("<p>The 7:42 left on time for once.</p>");
        streamEvent.Status.Visibility.Should().Be(StatusVisibility.Public);
        streamEvent.Status.EditedAt.Should().BeNull();
    }

    [Fact]
    public void AStatusUpdate_IsAStatusEditEvent_WithTheHashtagStream() {
        var streamEvent = Parse("mastodon/stream-status-update.json").Should().BeOfType<StatusEditEvent>().Subject;

        streamEvent.Streams.Should().Equal("hashtag", "trains");
        streamEvent.Status.Id.Should().Be("113598300000000001");
        streamEvent.Status.EditedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 11, 5, 0, TimeSpan.Zero));
    }

    [Fact]
    public void ADelete_IsADeleteEvent_WithTheStatusId() {
        var streamEvent = Parse("mastodon/stream-delete.json").Should().BeOfType<DeleteEvent>().Subject;

        streamEvent.Streams.Should().Equal("public:local");
        streamEvent.StatusId.Should().Be("113598300000000002");
    }

    [Fact]
    public void ANotification_IsANotificationEvent() {
        var streamEvent = Parse("mastodon/stream-notification.json").Should().BeOfType<NotificationEvent>().Subject;

        streamEvent.Streams.Should().Equal("user:notification");
        streamEvent.Notification.Id.Should().Be("34975861");
        streamEvent.Notification.Type.Should().Be(NotificationType.Mention);
        streamEvent.Notification.Account.Acct.Should().Be("bob@example.org");
        streamEvent.Notification.Status!.Visibility.Should().Be(StatusVisibility.Direct);
    }

    [Fact]
    public void AConversation_IsAConversationEvent() {
        var streamEvent = Parse("mastodon/stream-conversation.json").Should().BeOfType<ConversationEvent>().Subject;

        streamEvent.Streams.Should().Equal("direct");
        streamEvent.Conversation.Id.Should().Be("418450");
        streamEvent.Conversation.Unread.Should().BeTrue();
        streamEvent.Conversation.Accounts.Should().ContainSingle().Which.Username.Should().Be("bob");
        streamEvent.Conversation.LastStatus!.Id.Should().Be("113598300000000003");
    }

    [Fact]
    public void FiltersChanged_IsAFiltersChangedEvent() =>
        Parse("mastodon/stream-filters-changed.json").Should().BeOfType<FiltersChangedEvent>()
            .Which.Streams.Should().Equal("user");

    [Fact]
    public void NotificationsMerged_IsANotificationsMergedEvent() =>
        Parse("mastodon/stream-notifications-merged.json").Should().BeOfType<NotificationsMergedEvent>()
            .Which.Streams.Should().Equal("user:notification");

    [Fact]
    public void AnErrorMessage_IsAStreamErrorEvent_WithItsStatus() {
        var streamEvent = Parse("mastodon/stream-error.json").Should().BeOfType<StreamErrorEvent>().Subject;

        streamEvent.Error.Should().Be("Unknown stream type");
        streamEvent.StatusCode.Should().Be(400);
        streamEvent.Streams.Should().BeEmpty();
    }

    [Fact]
    public void AnUnknownEvent_KeepsItsNameAndPayload() {
        var streamEvent = Parse("mastodon/stream-unknown.json").Should().BeOfType<UnknownStreamEvent>().Subject;

        streamEvent.EventName.Should().Be("announcement.delete");
        streamEvent.Payload.Should().Be("8");
        streamEvent.Streams.Should().Equal("user");
        logs.Lines.Should().BeEmpty();
    }

    [Fact]
    public void AnUnreadablePayload_IsAnUnknownEvent_AndAWarning() {
        var streamEvent = CreateParser().Parse("""{"stream":["user"],"event":"update","payload":"{not json"}""");

        var unknown = streamEvent.Should().BeOfType<UnknownStreamEvent>().Subject;
        unknown.EventName.Should().Be("update");
        unknown.Payload.Should().Be("{not json");
        logs.Lines.Should().ContainSingle().Which.Should().Contain("Warning").And.Contain("update");
    }

    [Fact]
    public void APayloadOfTheWrongShape_IsAnUnknownEvent() =>
        CreateParser().Parse("""{"stream":["user"],"event":"notification","payload":"[1,2]"}""")
            .Should().BeOfType<UnknownStreamEvent>().Which.EventName.Should().Be("notification");

    [Fact]
    public void AMissingPayload_IsAnUnknownEvent() =>
        CreateParser().Parse("""{"stream":["user"],"event":"update"}""")
            .Should().BeOfType<UnknownStreamEvent>().Which.Payload.Should().BeNull();

    [Fact]
    public void AMessageThatIsNotJson_IsAnUnknownEvent_WithTheWholeMessage() {
        var unknown = CreateParser().Parse("not json at all").Should().BeOfType<UnknownStreamEvent>().Subject;

        unknown.EventName.Should().BeEmpty();
        unknown.Payload.Should().Be("not json at all");
        logs.Lines.Should().ContainSingle().Which.Should().Contain("Warning");
    }

    [Fact]
    public void APayloadSentAsAnObject_IsRead() {
        var status = Fixture.Read("mastodon/status.json");

        CreateParser().Parse($$"""{"stream":["public"],"event":"update","payload":{{status}}}""")
            .Should().BeOfType<StatusEvent>().Which.Status.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void AStreamNamedAlone_AndADeleteSentAsANumber_AreRead() {
        var streamEvent = CreateParser().Parse("""{"stream":"public","event":"delete","payload":12345}""");

        var delete = streamEvent.Should().BeOfType<DeleteEvent>().Subject;
        delete.Streams.Should().Equal("public");
        delete.StatusId.Should().Be("12345");
    }

    private StreamEvent Parse(string fixture) => CreateParser().Parse(Fixture.Read(fixture));

    private StreamMessageParser CreateParser() => new(logs.CreateLogger("Streaming"));
}
