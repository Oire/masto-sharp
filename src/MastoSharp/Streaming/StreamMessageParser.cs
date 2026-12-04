using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// Reads a streaming server's message (<c>{"stream": […], "event": "…", "payload": "…"}</c>, the
/// payload JSON inside a string) into its <see cref="StreamEvent"/>. It never throws: a message or
/// payload it cannot read becomes an <see cref="UnknownStreamEvent"/> and a log warning.
/// </summary>
internal sealed partial class StreamMessageParser {
    private readonly ILogger logger;

    public StreamMessageParser(ILogger logger) => this.logger = logger;

    /// <summary>Reads one message.</summary>
    public StreamEvent Parse(string message) {
        JsonDocument document;

        try {
            document = JsonDocument.Parse(message);
        } catch (JsonException) {
            LogNotJson();

            return new UnknownStreamEvent(string.Empty, message, []);
        }

        using (document) {
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object) {
                LogNotJson();

                return new UnknownStreamEvent(string.Empty, message, []);
            }

            var streams = ReadStreams(root);
            var eventName =
                root.TryGetProperty("event", out var eventElement) && eventElement.ValueKind == JsonValueKind.String
                    ? eventElement.GetString() ?? string.Empty
                    : string.Empty;

            if (eventName.Length == 0 && root.TryGetProperty("error", out var error)) {
                return new StreamErrorEvent(
                    error.ValueKind == JsonValueKind.String ? error.GetString() ?? string.Empty : error.GetRawText(),
                    ReadStatus(root), streams);
            }

            var payload = ReadPayload(root);

            return eventName switch {
                "update" => ParseEntity(eventName, payload, streams, MastodonJsonContext.Default.Status,
                    status => new StatusEvent(status, streams)),
                "status.update" => ParseEntity(eventName, payload, streams, MastodonJsonContext.Default.Status,
                    status => new StatusEditEvent(status, streams)),
                "notification" => ParseEntity(eventName, payload, streams, MastodonJsonContext.Default.Notification,
                    notification => new NotificationEvent(notification, streams)),
                "conversation" => ParseEntity(eventName, payload, streams, MastodonJsonContext.Default.Conversation,
                    conversation => new ConversationEvent(conversation, streams)),
                "delete" => ParseId(eventName, payload, streams, id => new DeleteEvent(id, streams)),
                "filters_changed" => new FiltersChangedEvent(streams),
                "notifications_merged" => new NotificationsMergedEvent(streams),
                "announcement" => ParseEntity(eventName, payload, streams, MastodonJsonContext.Default.Announcement,
                    announcement => new AnnouncementEvent(announcement, streams)),
                "announcement.reaction" => ParseEntity(eventName, payload, streams,
                    InternalJsonContext.Default.AnnouncementReactionPayload,
                    reaction => CreateReactionEvent(eventName, payload, reaction, streams)),
                "announcement.delete" => ParseId(eventName, payload, streams,
                    id => new AnnouncementDeleteEvent(id, streams)),
                "pleroma:chat_update" => ParseEntity(eventName, payload, streams, MastodonJsonContext.Default.Chat,
                    chat => new ChatUpdateEvent(chat, streams)),
                _ => new UnknownStreamEvent(eventName, payload, streams),
            };
        }
    }

    private static IReadOnlyList<string> ReadStreams(JsonElement root) {
        if (!root.TryGetProperty("stream", out var stream)) {
            return [];
        }

        return stream.ValueKind switch {
            // Mastodon sends an array; older servers sent the name alone.
            JsonValueKind.Array => [
                .. stream.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => item.GetString() ?? string.Empty),
            ],
            JsonValueKind.String => [stream.GetString() ?? string.Empty],
            _ => [],
        };
    }

    private static int? ReadStatus(JsonElement root) =>
        root.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.Number
        && status.TryGetInt32(out var code)
            ? code
            : null;

    private static string? ReadPayload(JsonElement root) {
        if (!root.TryGetProperty("payload", out var payload)) {
            return null;
        }

        return payload.ValueKind switch {
            JsonValueKind.String => payload.GetString(),
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            // A server that sends the payload as JSON itself, not inside a string.
            _ => payload.GetRawText(),
        };
    }

    private StreamEvent ParseEntity<T>(
        string eventName, string? payload, IReadOnlyList<string> streams, JsonTypeInfo<T> type,
        Func<T, StreamEvent> create) where T : class {
        if (payload is null) {
            LogUnreadablePayload(eventName, null);

            return new UnknownStreamEvent(eventName, payload, streams);
        }

        try {
            if (JsonSerializer.Deserialize(payload, type) is { } entity) {
                return create(entity);
            }
        } catch (JsonException exception) {
            LogUnreadablePayload(eventName, exception);

            return new UnknownStreamEvent(eventName, payload, streams);
        }

        LogUnreadablePayload(eventName, null);

        return new UnknownStreamEvent(eventName, payload, streams);
    }

    // The payload of a deletion is the ID alone, not JSON.
    private StreamEvent ParseId(
        string eventName, string? payload, IReadOnlyList<string> streams, Func<string, StreamEvent> create) {
        if (string.IsNullOrWhiteSpace(payload)) {
            LogUnreadablePayload(eventName, null);

            return new UnknownStreamEvent(eventName, payload, streams);
        }

        return create(payload.Trim());
    }

    private StreamEvent CreateReactionEvent(
        string eventName, string? payload, AnnouncementReactionPayload reaction, IReadOnlyList<string> streams) {
        if (string.IsNullOrEmpty(reaction.AnnouncementId) || string.IsNullOrEmpty(reaction.Name)) {
            LogUnreadablePayload(eventName, null);

            return new UnknownStreamEvent(eventName, payload, streams);
        }

        return new AnnouncementReactionEvent(reaction.AnnouncementId, reaction.Name, reaction.Count, streams);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read a streaming message: it is not a JSON object")]
    private partial void LogNotJson();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the payload of a streaming {EventName} event")]
    private partial void LogUnreadablePayload(string eventName, Exception? exception);
}
