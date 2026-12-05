using Microsoft.Extensions.Time.Testing;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Streaming;

public class StreamingConnectionTests {
    private const string Token = "streaming-secret-token";

    private static readonly DateTimeOffset Start = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryStreamingTransport transport = new();
    private readonly FakeTimeProvider clock = new(Start);
    private readonly CapturingLoggerProvider logs = new();

    [Fact]
    public async Task EveryEventFixture_IsReadThroughTheConnection_InOrder() {
        string[] fixtures = [
            "stream-update.json", "stream-status-update.json", "stream-delete.json", "stream-notification.json",
            "stream-conversation.json", "stream-filters-changed.json", "stream-notifications-merged.json",
            "stream-error.json", "stream-unknown.json",
        ];

        foreach (var fixture in fixtures) {
            transport.EnqueueMessage(Fixture.Read("mastodon/" + fixture));
        }

        await using var connection = await ConnectAsync();
        await using var reader = new StreamEventReader(connection);

        await reader.NextAsync<ConnectedEvent>();
        (await reader.NextAsync<StatusEvent>()).Status.Id.Should().Be("113598300000000001");
        (await reader.NextAsync<StatusEditEvent>()).Status.EditedAt.Should().NotBeNull();
        (await reader.NextAsync<DeleteEvent>()).StatusId.Should().Be("113598300000000002");
        (await reader.NextAsync<NotificationEvent>()).Notification.Type.Should().Be(NotificationType.Mention);
        (await reader.NextAsync<ConversationEvent>()).Conversation.Id.Should().Be("418450");
        await reader.NextAsync<FiltersChangedEvent>();
        await reader.NextAsync<NotificationsMergedEvent>();
        (await reader.NextAsync<StreamErrorEvent>()).Error.Should().Be("Unknown stream type");
        (await reader.NextAsync<UnknownStreamEvent>()).EventName.Should().Be("encrypted_message");
    }

    [Fact]
    public async Task AnUnparseablePayload_IsAnUnknownEvent_AndTheStreamGoesOn() {
        transport.EnqueueMessage("""{"stream":["user"],"event":"update","payload":"{broken"}""");
        transport.EnqueueMessage(Fixture.Read("mastodon/stream-delete.json"));

        await using var connection = await ConnectAsync();
        await using var reader = new StreamEventReader(connection);

        await reader.NextAsync<ConnectedEvent>();
        (await reader.NextAsync<UnknownStreamEvent>()).Payload.Should().Be("{broken");
        await reader.NextAsync<DeleteEvent>();
        logs.Lines.Should().Contain(line => line.Contains("Warning", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Subscriptions_AreSentAsMessages_OnceEach() {
        await using var connection = await ConnectAsync();
        // Before the socket opens or after: either way it is sent once.
        await connection.SubscribeAsync(StreamName.User);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        await connection.SubscribeAsync(StreamName.Hashtag("#Trains"));
        await connection.SubscribeAsync(StreamName.HashtagLocal("trains"));
        await connection.SubscribeAsync(StreamName.List("12"));
        await connection.SubscribeAsync(StreamName.PublicLocalMedia);
        await connection.SubscribeAsync(StreamName.User);
        await connection.UnsubscribeAsync(StreamName.Hashtag("Trains"));
        await connection.UnsubscribeAsync(StreamName.Direct);

        transport.SentMessages.Should().Equal(
            """{"type":"subscribe","stream":"user"}""",
            """{"type":"subscribe","stream":"hashtag","tag":"Trains"}""",
            """{"type":"subscribe","stream":"hashtag:local","tag":"trains"}""",
            """{"type":"subscribe","stream":"list","list":"12"}""",
            """{"type":"subscribe","stream":"public:local:media"}""",
            """{"type":"unsubscribe","stream":"hashtag","tag":"Trains"}""");
        connection.Subscriptions.Should().Equal(
            StreamName.User, StreamName.HashtagLocal("trains"), StreamName.List("12"), StreamName.PublicLocalMedia);
        transport.Connections.Should().ContainSingle();
    }

    [Fact]
    public async Task OnTheSharedSocket_AnUnsubscribedStreamsEvents_AreDropped_UntilItIsSubscribedAgain() {
        await using var connection = await ConnectAsync();
        await connection.SubscribeAsync(StreamName.User);
        await connection.SubscribeAsync(StreamName.Hashtag("Trains"));
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        await connection.UnsubscribeAsync(StreamName.Hashtag("Trains"));
        // A server that ignores unsubscribe, or events already on their way.
        transport.Enqueue(new DeleteEvent("1", ["hashtag", "Trains"]));
        transport.Enqueue(new DeleteEvent("2", ["hashtag", "trains"]));
        var user = new DeleteEvent("3", ["user"]);
        var unnamed = new DeleteEvent("4", []);
        var otherTag = new DeleteEvent("5", ["hashtag", "planes"]);
        transport.Enqueue(user);
        transport.Enqueue(unnamed);
        transport.Enqueue(otherTag);

        (await reader.NextAsync()).Should().BeSameAs(user);
        (await reader.NextAsync()).Should().BeSameAs(unnamed);
        (await reader.NextAsync()).Should().BeSameAs(otherTag);

        await connection.SubscribeAsync(StreamName.Hashtag("Trains"));
        var again = new DeleteEvent("6", ["hashtag", "Trains"]);
        transport.Enqueue(again);

        (await reader.NextAsync()).Should().BeSameAs(again);
    }

    [Fact]
    public async Task ChangesCanceledWhileAnotherSends_AreNotRecorded_AndSubscribingAgainSends() {
        var gated = new GatedStreamingTransport();
        await using var connection = await ConnectAsync(through: gated);
        await connection.SubscribeAsync(StreamName.User);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        gated.HoldSends();
        var waiting = gated.SendWaiting;
        var list = connection.SubscribeAsync(StreamName.List("12"));
        await waiting.WaitAsync(TimeSpan.FromSeconds(10));

        using var cancel = new CancellationTokenSource();
        var trains = connection.SubscribeAsync(StreamName.Hashtag("trains"), cancel.Token);
        var user = connection.UnsubscribeAsync(StreamName.User, cancel.Token);
        await cancel.CancelAsync();

        await FluentActions.Awaiting(() => trains).Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Awaiting(() => user).Should().ThrowAsync<OperationCanceledException>();
        gated.ReleaseSends();
        await list.WaitAsync(TimeSpan.FromSeconds(10));
        connection.Subscriptions.Should().Equal(StreamName.User, StreamName.List("12"));

        await connection.SubscribeAsync(StreamName.Hashtag("trains"));

        connection.Subscriptions.Should().Equal(StreamName.User, StreamName.List("12"), StreamName.Hashtag("trains"));
        gated.Inner.SentMessages.Should().Equal(
            """{"type":"subscribe","stream":"user"}""",
            """{"type":"subscribe","stream":"list","list":"12"}""",
            """{"type":"subscribe","stream":"hashtag","tag":"trains"}""");
    }

    [Fact]
    public async Task AnUnsubscribeCanceledWhileItSends_IsUndone() {
        var gated = new GatedStreamingTransport();
        await using var connection = await ConnectAsync(through: gated);
        await connection.SubscribeAsync(StreamName.User);
        await connection.SubscribeAsync(StreamName.List("12"));
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        gated.HoldSends();
        using var cancel = new CancellationTokenSource();
        var waiting = gated.SendWaiting;
        var unsubscribe = connection.UnsubscribeAsync(StreamName.User, cancel.Token);
        await waiting.WaitAsync(TimeSpan.FromSeconds(10));
        await cancel.CancelAsync();

        await FluentActions.Awaiting(() => unsubscribe).Should().ThrowAsync<OperationCanceledException>();
        gated.ReleaseSends();
        connection.Subscriptions.Should().Equal(StreamName.User, StreamName.List("12"));

        // Still subscribed, so its events are kept.
        var user = new DeleteEvent("1", ["user"]);
        gated.Inner.Enqueue(user);
        (await reader.NextAsync()).Should().BeSameAs(user);
    }

    [Fact]
    public async Task ASubscribeCanceledBeforeOrWhileItSends_IsNotRecorded_AndARetrySends() {
        var gated = new GatedStreamingTransport();
        await using var connection = await ConnectAsync(through: gated);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();
        await FluentActions.Awaiting(() => connection.SubscribeAsync(StreamName.User, canceled.Token))
            .Should().ThrowAsync<OperationCanceledException>();
        connection.Subscriptions.Should().BeEmpty();

        gated.HoldSends();
        using var cancel = new CancellationTokenSource();
        var waiting = gated.SendWaiting;
        var subscribe = connection.SubscribeAsync(StreamName.User, cancel.Token);
        await waiting.WaitAsync(TimeSpan.FromSeconds(10));
        await cancel.CancelAsync();

        await FluentActions.Awaiting(() => subscribe).Should().ThrowAsync<OperationCanceledException>();
        gated.ReleaseSends();
        connection.Subscriptions.Should().BeEmpty();

        await connection.SubscribeAsync(StreamName.User);

        connection.Subscriptions.Should().Equal(StreamName.User);
        gated.Inner.SentMessages.Should().Equal("""{"type":"subscribe","stream":"user"}""");
    }

    [Fact]
    public async Task AnUnsubscribeAndASubscribeAtOnce_LeaveTheServerAsTheSubscriptionsSay() {
        var trains = StreamName.Hashtag("trains");
        await using var connection = await ConnectAsync();
        await connection.SubscribeAsync(trains);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        for (var i = 0; i < 200; i++) {
            await Task.WhenAll(
                Task.Run(() => connection.UnsubscribeAsync(trains)), Task.Run(() => connection.SubscribeAsync(trains)));

            transport.SentMessages[^1].Should().StartWith(
                connection.Subscriptions.Contains(trains) ? """{"type":"subscribe",""" : """{"type":"unsubscribe",""");
        }
    }

    [Fact]
    public async Task ASendThatFails_DropsTheSocket_AndTheReconnectSendsTheSubscription() {
        var gated = new GatedStreamingTransport();
        await using var connection = await ConnectAsync(through: gated);
        await connection.SubscribeAsync(StreamName.User);
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        var broken = new IOException("Broken pipe");
        gated.FailNextSend(broken);
        await connection.SubscribeAsync(StreamName.Hashtag("trains"));

        var disconnected = await reader.NextAsync<DisconnectedEvent>();
        disconnected.Exception.Should().BeSameAs(broken);
        clock.Advance(disconnected.RetryIn);
        (await reader.NextAsync<ConnectedEvent>()).IsReconnect.Should().BeTrue();

        connection.Subscriptions.Should().Equal(StreamName.User, StreamName.Hashtag("trains"));
        gated.Inner.SentMessages.Should().Equal(
            """{"type":"subscribe","stream":"user"}""",
            """{"type":"subscribe","stream":"user"}""",
            """{"type":"subscribe","stream":"hashtag","tag":"trains"}""");
    }

    [Fact]
    public async Task AReconnect_IsReported_InOrder_AndSendsEverySubscriptionAgain() {
        await using var connection = await ConnectAsync();
        await connection.SubscribeAsync(StreamName.User);
        await connection.SubscribeAsync(StreamName.List("12"));
        await using var reader = new StreamEventReader(connection);

        var first = await reader.NextAsync<ConnectedEvent>();
        first.IsReconnect.Should().BeFalse();
        first.DisconnectedAt.Should().BeNull();
        first.LastEventAt.Should().BeNull();

        clock.Advance(TimeSpan.FromSeconds(5));
        var before = new DeleteEvent("1", ["user"]);
        transport.Enqueue(before);
        (await reader.NextAsync()).Should().BeSameAs(before);

        clock.Advance(TimeSpan.FromSeconds(10));
        var reset = new IOException("Connection reset");
        transport.Disconnect(reset);
        var after = new DeleteEvent("2", ["user"]);
        transport.Enqueue(after);

        var disconnected = await reader.NextAsync<DisconnectedEvent>();
        disconnected.Exception.Should().BeSameAs(reset);
        disconnected.RetryIn.TotalSeconds.Should().BeInRange(0.8, 1.2);
        disconnected.Streams.Should().BeEmpty();

        clock.Advance(disconnected.RetryIn);
        var reconnected = await reader.NextAsync<ConnectedEvent>();
        reconnected.IsReconnect.Should().BeTrue();
        reconnected.DisconnectedAt.Should().Be(Start.AddSeconds(15));
        reconnected.LastEventAt.Should().Be(Start.AddSeconds(5));
        (await reader.NextAsync()).Should().BeSameAs(after);

        transport.Connections.Should().HaveCount(2);
        transport.SentMessages.Should().Equal(
            """{"type":"subscribe","stream":"user"}""", """{"type":"subscribe","stream":"list","list":"12"}""",
            """{"type":"subscribe","stream":"user"}""", """{"type":"subscribe","stream":"list","list":"12"}""");
    }

    [Fact]
    public async Task FailedConnects_BackOff_AndAConnectionThatLasted_ResetsTheBackoff() {
        transport.FailNextConnect(503);
        transport.FailNextConnect(502);
        transport.FailNextConnect(503);

        await using var connection = await ConnectAsync();
        await using var reader = new StreamEventReader(connection);

        double[][] ranges = [[0.8, 1.2], [1.6, 2.4], [3.2, 4.8]];

        foreach (var range in ranges) {
            var disconnected = await reader.NextAsync<DisconnectedEvent>();
            disconnected.Exception.Should().BeOfType<StreamingConnectException>()
                .Which.IsTransient.Should().BeTrue();
            disconnected.RetryIn.TotalSeconds.Should().BeInRange(range[0], range[1]);
            clock.Advance(disconnected.RetryIn);
        }

        // Never connected before: not a reconnect.
        (await reader.NextAsync<ConnectedEvent>()).IsReconnect.Should().BeFalse();

        clock.Advance(TimeSpan.FromSeconds(30));
        transport.Disconnect();
        var early = await reader.NextAsync<DisconnectedEvent>();
        early.RetryIn.TotalSeconds.Should().BeInRange(6.4, 9.6);
        clock.Advance(early.RetryIn);
        (await reader.NextAsync<ConnectedEvent>()).IsReconnect.Should().BeTrue();

        clock.Advance(TimeSpan.FromSeconds(60));
        transport.Disconnect();
        (await reader.NextAsync<DisconnectedEvent>()).RetryIn.TotalSeconds.Should().BeInRange(0.8, 1.2);
    }

    [Fact]
    public async Task ARefusedTokenOnReconnect_EndsTheReading_WithUnauthorized() {
        await using var connection = await ConnectAsync();
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        transport.FailNextConnect(401);
        transport.Disconnect();
        var disconnected = await reader.NextAsync<DisconnectedEvent>();
        clock.Advance(disconnected.RetryIn);

        await FluentActions.Awaiting(reader.MoveNextAsync).Should().ThrowAsync<MastodonUnauthorizedException>();
        transport.Connections.Should().ContainSingle();
    }

    [Fact]
    public async Task ARefusedTokenAtFirst_EndsTheReading() {
        transport.FailNextConnect(401);

        await using var connection = await ConnectAsync();
        await using var reader = new StreamEventReader(connection);

        var exception = await FluentActions.Awaiting(reader.MoveNextAsync).Should()
            .ThrowAsync<MastodonUnauthorizedException>();
        exception.Which.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PerStream_OpensOneSocketPerStream_WithTheStreamInTheQuery() {
        await using var connection = await ConnectAsync(new StreamingOptions { Multiplex = MultiplexMode.PerStream });
        await using var reader = new StreamEventReader(connection);
        connection.Mode.Should().Be(MultiplexMode.PerStream);
        transport.Connections.Should().BeEmpty();

        await connection.SubscribeAsync(StreamName.User);
        await connection.SubscribeAsync(StreamName.Hashtag("trains"));
        await connection.SubscribeAsync(StreamName.User);

        var connected = new[] { await reader.NextAsync<ConnectedEvent>(), await reader.NextAsync<ConnectedEvent>() };
        connected.Select(streamEvent => string.Join(' ', streamEvent.Streams))
            .Should().BeEquivalentTo("user", "hashtag trains");
        transport.Connections.Select(uri => uri.Query)
            .Should().BeEquivalentTo("?stream=user", "?stream=hashtag&tag=trains");
        transport.SentMessages.Should().BeEmpty();

        await connection.UnsubscribeAsync(StreamName.User);
        connection.Subscriptions.Should().Equal(StreamName.Hashtag("trains"));
    }

    [Theory]
    [InlineData("3.2.0", MultiplexMode.PerStream)]
    [InlineData("3.3.0", MultiplexMode.Multiplexed)]
    [InlineData("4.3.0", MultiplexMode.Multiplexed)]
    public async Task Auto_DecidesFromTheMastodonVersion(string version, MultiplexMode expected) {
        ServerVersion.TryParse(version, out var parsed).Should().BeTrue();
        var server = new ServerInfo {
            Software = ServerSoftware.Mastodon,
            Version = parsed,
            ApiBaseUri = new Uri("https://social.example.com/"),
        };

        await using var connection = await ConnectAsync(server: server);

        connection.Mode.Should().Be(expected);
    }

    [Theory]
    [InlineData("3.1.0")]
    [InlineData("3.20.1")]
    public async Task Auto_OpensASocketPerStream_OnAkkoma_WhichNeverTakesUnsubscribe(string version) {
        ServerVersion.TryParse(version, out var parsed).Should().BeTrue();
        var server = new ServerInfo {
            Software = ServerSoftware.Akkoma,
            Version = parsed,
            ApiBaseUri = new Uri("https://social.example.com/"),
        };

        await using var connection = await ConnectAsync(server: server);
        await connection.SubscribeAsync(StreamName.List("12"));
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        connection.Mode.Should().Be(MultiplexMode.PerStream);
        transport.Connections.Single().Query.Should().Be("?stream=list&list=12");
        transport.SentMessages.Should().BeEmpty();
    }

    [Fact]
    public async Task Auto_MultiplexesOnAServerTheTableDoesNotKnow() {
        var server = new ServerInfo {
            Software = ServerSoftware.GoToSocial,
            ApiBaseUri = new Uri("https://social.example.com/"),
        };

        await using var connection = await ConnectAsync(server: server);

        connection.Mode.Should().Be(MultiplexMode.Multiplexed);
    }

    [Fact]
    public async Task Auto_MultiplexesWhenDetectionFails() {
        var handler = new FakeHttpHandler();
        var client = handler.CreateMastodonClient(Token, new MastodonClientOptions { TimeProvider = clock });

        await using var connection =
            await client.Streaming.ConnectAsync(new StreamingOptions { Transport = transport });

        connection.Mode.Should().Be(MultiplexMode.Multiplexed);
        handler.Requests.Should().NotBeEmpty();
    }

    [Fact]
    public async Task AFullBuffer_DropsTheOldest_AndSaysSoOnce_BeforeTheNewest() {
        await using var connection = await ConnectAsync(new StreamingOptions { BufferSize = 5 });

        for (var i = 1; i <= 10; i++) {
            transport.Enqueue(new DeleteEvent(i.ToString(System.Globalization.CultureInfo.InvariantCulture), []));
        }

        // The connected event and the ten deletions: eleven events, six of them dropped.
        await WaitUntilAsync(() => connection.PendingDropCount == 6);
        await using var reader = new StreamEventReader(connection);

        (await reader.NextAsync<EventsDroppedEvent>()).Count.Should().Be(6);

        for (var i = 6; i <= 10; i++) {
            (await reader.NextAsync<DeleteEvent>()).StatusId
                .Should().Be(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        transport.Enqueue(new DeleteEvent("11", []));
        (await reader.NextAsync<DeleteEvent>()).StatusId.Should().Be("11");
    }

    [Fact]
    public async Task DisposingDuringARead_EndsTheReading() {
        var connection = await ConnectAsync();
        var received = new List<StreamEvent>();
        var firstEvent = new TaskCompletionSource();

        var reading = Task.Run(async () => {
            await foreach (var streamEvent in connection.ReadEventsAsync()) {
                received.Add(streamEvent);
                firstEvent.TrySetResult();
            }
        });

        await firstEvent.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await connection.DisposeAsync();

        await reading.WaitAsync(TimeSpan.FromSeconds(10));
        received.Should().ContainSingle().Which.Should().BeOfType<ConnectedEvent>();
        await FluentActions.Awaiting(() => connection.SubscribeAsync(StreamName.User))
            .Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task ASecondReader_IsRefused() {
        await using var connection = await ConnectAsync();
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        await using var second = connection.ReadEventsAsync().GetAsyncEnumerator();

        await FluentActions.Awaiting(() => second.MoveNextAsync().AsTask())
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task TheToken_GoesAsTheSubprotocol_OrInTheQuery_AndNeverIntoTheLogs() {
        await using (var connection = await ConnectAsync()) {
            await using var reader = new StreamEventReader(connection);
            await reader.NextAsync<ConnectedEvent>();
            transport.FailNextConnect(503);
            transport.EnqueueMessage("""{"event":"update","payload":"{broken"}""");
            transport.Disconnect(new IOException("reset"));
            await reader.NextAsync<UnknownStreamEvent>();
            clock.Advance((await reader.NextAsync<DisconnectedEvent>()).RetryIn);
            clock.Advance((await reader.NextAsync<DisconnectedEvent>()).RetryIn);
            await reader.NextAsync<ConnectedEvent>();
        }

        transport.Connections.Should().OnlyContain(uri => !uri.AbsoluteUri.Contains(Token, StringComparison.Ordinal));

        await using (var connection = await ConnectAsync(new StreamingOptions { TokenInQuery = true })) {
            await using var reader = new StreamEventReader(connection);
            await reader.NextAsync<ConnectedEvent>();
        }

        transport.Connections[^1].Query.Should().Be("?access_token=" + Token);
        logs.Lines.Should().NotBeEmpty();
        logs.Lines.Should().OnlyContain(line => !line.Contains(Token, StringComparison.Ordinal));
    }

    private Task<StreamingConnection> ConnectAsync(
        StreamingOptions? options = null, ServerInfo? server = null, IStreamingTransport? through = null) {
        var client = new MastodonClient(
            new Uri("https://social.example.com"), Token,
            new MastodonClientOptions {
                TimeProvider = clock,
                LoggerFactory = logs,
                Server = server ?? new ServerInfo {
                    Software = ServerSoftware.Mastodon,
                    Version = new ServerVersion(4, 3, 0),
                    ApiBaseUri = new Uri("https://social.example.com/"),
                },
            });

        return client.Streaming.ConnectAsync(
            (options ?? new StreamingOptions()) with { Transport = through ?? transport, Random = new Random(11) });
    }

    private static async Task WaitUntilAsync(Func<bool> condition) {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (!condition()) {
            DateTime.UtcNow.Should().BeBefore(deadline, "the condition should have come true");
            await Task.Delay(10);
        }
    }
}
