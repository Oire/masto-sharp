using Oire.MastoSharp.Models;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Streaming;

/// <summary>
/// <see cref="InMemoryStreamingTransport"/> as an application's own tests would use it: only public
/// members, events built through their public constructors.
/// </summary>
public class InMemoryStreamingTransportTests {
    [Fact]
    public async Task EveryEventType_BuiltByTheCaller_ComesOutUnchanged_AndInOrder() {
        var transport = new InMemoryStreamingTransport();
        IReadOnlyList<string> user = ["user"];
        var status = new Status { Id = "1", Content = "<p>Hello</p>" };
        StreamEvent[] events = [
            new StatusEvent(status, user),
            new StatusEditEvent(status with { Content = "<p>Hello, edited</p>" }, user),
            new DeleteEvent("1", ["public"]),
            new NotificationEvent(
                new Notification { Id = "7", Type = NotificationType.Mention }, ["user:notification"]),
            new ConversationEvent(new Conversation { Id = "3", Unread = true, LastStatus = status }, ["direct"]),
            new FiltersChangedEvent(user),
            new NotificationsMergedEvent(user),
            new AnnouncementEvent(new Announcement { Id = "8", Content = "<p>Maintenance tonight</p>" }, user),
            new AnnouncementReactionEvent("8", "👍", 3, user),
            new AnnouncementDeleteEvent("8", user),
            new ConnectedEvent(isReconnect: true, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, []),
            new DisconnectedEvent(new IOException("reset"), TimeSpan.FromSeconds(2), []),
            new StreamErrorEvent("Unknown stream type", 400, []),
            new EventsDroppedEvent(5),
            new UnknownStreamEvent("encrypted_message", """{"id":"8"}""", user),
        ];

        foreach (var streamEvent in events) {
            transport.Enqueue(streamEvent);
        }

        await using var connection = await ConnectAsync(transport);
        await using var reader = new StreamEventReader(connection);

        var connected = await reader.NextAsync<ConnectedEvent>();
        connected.IsReconnect.Should().BeFalse();

        foreach (var expected in events) {
            (await reader.NextAsync()).Should().BeSameAs(expected);
        }
    }

    [Fact]
    public async Task AServerMessage_IsParsed() {
        var transport = new InMemoryStreamingTransport();
        transport.EnqueueMessage("""{"stream":["user"],"event":"delete","payload":"113598300000000002"}""");

        await using var connection = await ConnectAsync(transport);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        var delete = await reader.NextAsync<DeleteEvent>();
        delete.StatusId.Should().Be("113598300000000002");
        delete.Streams.Should().Equal("user");
    }

    [Fact]
    public async Task TheAnnouncementMessages_AreParsed() {
        var transport = new InMemoryStreamingTransport();
        transport.EnqueueMessage(Fixture.Read("mastodon/stream-announcement.json"));
        transport.EnqueueMessage(Fixture.Read("mastodon/stream-announcement-reaction.json"));
        transport.EnqueueMessage(Fixture.Read("mastodon/stream-announcement-delete.json"));

        await using var connection = await ConnectAsync(transport);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        (await reader.NextAsync<AnnouncementEvent>()).Announcement.Id.Should().Be("9");
        var reaction = await reader.NextAsync<AnnouncementReactionEvent>();
        reaction.AnnouncementId.Should().Be("8");
        reaction.Name.Should().Be("👍");
        reaction.Count.Should().Be(13);
        (await reader.NextAsync<AnnouncementDeleteEvent>()).AnnouncementId.Should().Be("8");
    }

    [Fact]
    public void TheAnnouncementEvents_RefuseNullArguments() {
        IReadOnlyList<string> user = ["user"];

        FluentActions.Invoking(() => new AnnouncementEvent(null!, user))
            .Should().Throw<ArgumentNullException>().WithParameterName("announcement");
        FluentActions.Invoking(() => new AnnouncementReactionEvent(null!, "👍", 1, user))
            .Should().Throw<ArgumentNullException>().WithParameterName("announcementId");
        FluentActions.Invoking(() => new AnnouncementReactionEvent("8", null!, 1, user))
            .Should().Throw<ArgumentNullException>().WithParameterName("name");
        FluentActions.Invoking(() => new AnnouncementDeleteEvent(null!, user))
            .Should().Throw<ArgumentNullException>().WithParameterName("announcementId");
        new AnnouncementDeleteEvent("8", null!).Streams.Should().BeEmpty();
    }

    [Fact]
    public async Task SubscribeMessages_AreRecorded_InOrder() {
        var transport = new InMemoryStreamingTransport();

        await using var connection = await ConnectAsync(transport);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();
        await connection.SubscribeAsync(StreamName.User);
        await connection.UnsubscribeAsync(StreamName.User);

        transport.SentMessages.Should().Equal(
            """{"type":"subscribe","stream":"user"}""", """{"type":"unsubscribe","stream":"user"}""");
        transport.Connections.Should().ContainSingle()
            .Which.AbsoluteUri.Should().Be("wss://social.example.com/api/v1/streaming");
    }

    [Fact]
    public async Task ADisconnect_IsFollowedByTheReconnect() {
        var transport = new InMemoryStreamingTransport();
        transport.Disconnect();

        await using var connection = await ConnectAsync(transport);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        var disconnected = await reader.NextAsync<DisconnectedEvent>();
        disconnected.Exception.Should().BeNull();
        // The library's own clock: the first reconnect waits about a second.
        (await reader.NextAsync<ConnectedEvent>()).IsReconnect.Should().BeTrue();
        transport.Connections.Should().HaveCount(2);
    }

    [Fact]
    public async Task ARefusedToken_EndsTheReading() {
        var transport = new InMemoryStreamingTransport();
        transport.FailNextConnect(401);

        await using var connection = await ConnectAsync(transport);
        await using var reader = new StreamEventReader(connection);

        await FluentActions.Awaiting(reader.MoveNextAsync).Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    private static Task<StreamingConnection> ConnectAsync(InMemoryStreamingTransport transport) =>
        new MastodonClient(new Uri("https://social.example.com"), "token").Streaming.ConnectAsync(
            new StreamingOptions { Transport = transport, Multiplex = MultiplexMode.Multiplexed });
}
