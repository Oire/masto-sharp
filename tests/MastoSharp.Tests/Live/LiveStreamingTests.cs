using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Streaming;
using Xunit.Abstractions;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// The live suite's streaming test: <c>alice</c> streams her user stream with
/// <see cref="MultiplexMode.Auto"/>, <c>bob</c> mentions her, and the notification arrives. On a
/// server that multiplexes (GoToSocial included), this checks its subscribe messages.
/// </summary>
[Collection(LiveCollection.Name)]
[Trait("Category", LiveServer.Category)]
public class LiveStreamingTests {
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private readonly ITestOutputHelper output;

    public LiveStreamingTests(ITestOutputHelper output) => this.output = output;

    [SkippableFact]
    public async Task AMention_ArrivesOnTheUserStream_WithinThirtySeconds() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        var bob = await LiveServer.GetBobAsync();
        var aliceAccount = await alice.Accounts.VerifyCredentialsAsync();
        var instance = await alice.Instance.GetAsync();

        // GoToSocial served over plain HTTP (GTS_PROTOCOL=http, for testing only) still gives its
        // streaming address as wss:// on the same host and port, where nothing speaks TLS; the
        // instance is left out there, so the client streams from its own address over ws://.
        var streaming = instance.Configuration.Urls.Streaming;
        var useInstance = !(LiveServer.Address!.Scheme == Uri.UriSchemeHttp
            && streaming.StartsWith("wss://", StringComparison.OrdinalIgnoreCase));
        output.WriteLine($"Instance streaming address: {streaming}{(useInstance ? string.Empty : " (not used)")}");

        await using var connection = await alice.Streaming.ConnectAsync(LiveServer.StreamingOptions with {
            Instance = useInstance ? instance : null,
            Multiplex = MultiplexMode.Auto,
        });
        output.WriteLine($"Streaming mode: {connection.Mode}");
        await connection.SubscribeAsync(StreamName.User);

        using var timeout = new CancellationTokenSource(Limit);
        await using var events = connection.ReadEventsAsync(timeout.Token).GetAsyncEnumerator(timeout.Token);

        // The first socket open, then a moment for the subscription to reach the server.
        while (await events.MoveNextAsync()) {
            if (events.Current is ConnectedEvent) {
                break;
            }

            output.WriteLine($"Before connecting: {Describe(events.Current)}");
        }

        await Task.Delay(TimeSpan.FromSeconds(2), timeout.Token);
        var mention = await bob.Statuses.PostAsync(
            new PostStatusParameters { Text = $"@{aliceAccount.Acct} a live streaming test." });

        try {
            Notification? received = null;

            while (received is null && await events.MoveNextAsync()) {
                output.WriteLine($"Event: {Describe(events.Current)}");

                if (events.Current is NotificationEvent { Notification: var notification }
                    && notification.Type == NotificationType.Mention && notification.Status?.Id == mention.Id) {
                    received = notification;
                }
            }

            received.Should().NotBeNull("bob's mention should arrive on alice's user stream within {0}", Limit);
            received!.Account.Acct.Should().StartWith("bob");
        } finally {
            await bob.Statuses.DeleteAsync(mention.Id);
        }
    }

    private static string Describe(StreamEvent streamEvent) => streamEvent is DisconnectedEvent { Exception: { } exception }
        ? $"{nameof(DisconnectedEvent)} ({exception.GetType().Name}: {exception.Message}"
            + (exception.InnerException is { } inner ? $" / {inner.GetType().Name}: {inner.Message})" : ")")
        : streamEvent.GetType().Name;
}
