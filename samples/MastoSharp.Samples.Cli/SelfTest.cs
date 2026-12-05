using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Samples.Cli;

/// <summary>
/// Parses a few embedded JSON documents through the library, with no server: CI runs it on the
/// NativeAOT build, where a reflection-based serializer call or a trimmed-away type fails it.
/// </summary>
internal static class SelfTest {
    private const string StatusJson = """
        {
          "id": "113597841203456789",
          "created_at": "2026-12-03T14:22:05.123Z",
          "visibility": "unlisted",
          "content": "<p>Green tea or black for the <a href=\"https://example.com/tags/train\">#train</a>?</p>",
          "account": { "id": "1", "username": "alice", "acct": "alice", "display_name": "Alice" },
          "media_attachments": null,
          "tags": [{ "name": "train", "url": "https://example.com/tags/train" }]
        }
        """;

    private const string NotificationJson = """
        {
          "id": "34975861",
          "type": "a_type_from_the_future",
          "created_at": "2026-12-03T15:00:00Z",
          "account": { "id": "2", "username": "bob", "acct": "bob@example.org" }
        }
        """;

    private const string StreamMessageJson = """
        {"stream":["user"],"event":"delete","payload":"113597841203456789"}
        """;

    /// <summary>Runs the checks, printing one line each; returns 0 when every one passed.</summary>
    public static async Task<int> RunAsync() {
        Console.WriteLine($"MastoSharp {MastoSharpInfo.Version} self-test");

        try {
            var status = JsonSerializer.Deserialize(StatusJson, MastodonJsonContext.Default.Status)
                ?? throw new InvalidOperationException("The status parsed as null.");
            Check(status.Visibility == StatusVisibility.Unlisted, "the status's visibility");
            Check(status.MediaAttachments.Count == 0, "a null list reading as empty");
            Check(
                Display.StripTags(status.Content) == "Green tea or black for the #train?",
                "the status's text");
            var written = JsonSerializer.Serialize(status, MastodonJsonContext.Default.Status);
            Check(written.Contains("\"spoiler_text\"", StringComparison.Ordinal), "snake_case names when writing");
            Console.WriteLine($"Status: passed, by @{status.Account.Acct}");

            var notification = JsonSerializer.Deserialize(NotificationJson, MastodonJsonContext.Default.Notification)
                ?? throw new InvalidOperationException("The notification parsed as null.");
            Check(notification.Type.Value == "a_type_from_the_future", "an unknown notification type kept");
            Console.WriteLine($"Notification: passed, type {notification.Type}");

            Check(ServerVersion.TryParse("4.5.0-beta.2+glitch", out var version), "a version parsed");
            Check(version!.Major == 4 && version.Minor == 5, "the version's numbers");
            Console.WriteLine($"Version: passed, {version}");

            var deleted = await ReadStreamMessageAsync();
            Check(deleted.StatusId == "113597841203456789", "the deleted status's ID");
            Console.WriteLine($"Stream: passed, delete of {deleted.StatusId}");
        } catch (Exception exception)
            when (exception is InvalidOperationException or JsonException or OperationCanceledException) {
            Console.Error.WriteLine($"Self-test failed: {exception.Message}");

            return 1;
        }

        Console.WriteLine("Self-test passed.");

        return 0;
    }

    // A wire message through the streaming connection's parser, over the in-memory transport.
    private static async Task<DeleteEvent> ReadStreamMessageAsync() {
        var transport = new InMemoryStreamingTransport();
        transport.EnqueueMessage(StreamMessageJson);

        var client = new MastodonClient(new Uri("https://social.example.com"), "self-test");
        await using var connection = await client.Streaming.ConnectAsync(
            new StreamingOptions { Transport = transport, Multiplex = MultiplexMode.Multiplexed });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await foreach (var streamEvent in connection.ReadEventsAsync(timeout.Token)) {
            if (streamEvent is DeleteEvent deleted) {
                return deleted;
            }
        }

        throw new InvalidOperationException("The stream ended before the delete event.");
    }

    private static void Check(bool passed, string what) {
        if (!passed) {
            throw new InvalidOperationException($"Wrong: {what}.");
        }
    }
}
