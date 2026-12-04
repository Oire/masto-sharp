using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads both of Mastodon's quote forms into one <see cref="Quote"/>: the full one
/// (<c>state</c> and <c>quoted_status</c>) and the shallow one (<c>state</c> and
/// <c>quoted_status_id</c>), filling <see cref="Quote.QuotedStatusId"/> from whichever came; and
/// the quoted status itself, which Akkoma and Fedibird send as <c>quote</c>, as an accepted quote.
/// Writes <c>state</c>, <c>quoted_status</c> when there is one, and <c>quoted_status_id</c>,
/// which reads back to the same quote. The quoted status goes through the options' own
/// <see cref="Status"/> metadata, so no reflection is involved.
/// </summary>
internal sealed class QuoteConverter: JsonConverter<Quote> {
    private const string StateName = "state";
    private const string QuotedStatusName = "quoted_status";
    private const string QuotedStatusIdName = "quoted_status_id";
    private const string IdName = "id";

    public override Quote? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        if (reader.TokenType != JsonTokenType.StartObject) {
            throw new JsonException($"Expected an object for a quote, found {reader.TokenType}.");
        }

        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        // Akkoma and Fedibird send the quoted status itself, which only a status they let the user
        // see is: an accepted quote.
        if (!root.TryGetProperty(StateName, out _) && !root.TryGetProperty(QuotedStatusName, out _)
            && !root.TryGetProperty(QuotedStatusIdName, out _) && root.TryGetProperty(IdName, out _)) {
            var status = root.Deserialize(StatusInfo(options));

            return new Quote { State = QuoteState.Accepted, QuotedStatus = status, QuotedStatusId = status?.Id };
        }

        QuoteState state = default;
        Status? quotedStatus = null;
        string? quotedStatusId = null;

        if (root.TryGetProperty(StateName, out var stateElement) && stateElement.ValueKind == JsonValueKind.String) {
            state = new QuoteState(stateElement.GetString());
        }

        if (root.TryGetProperty(QuotedStatusName, out var statusElement)
            && statusElement.ValueKind != JsonValueKind.Null) {
            quotedStatus = statusElement.Deserialize(StatusInfo(options));
        }

        if (root.TryGetProperty(QuotedStatusIdName, out var idElement) && idElement.ValueKind != JsonValueKind.Null) {
            quotedStatusId = idElement.ValueKind == JsonValueKind.String
                ? idElement.GetString()
                : idElement.GetRawText();
        }

        return new Quote {
            State = state,
            QuotedStatus = quotedStatus,
            QuotedStatusId = quotedStatusId ?? quotedStatus?.Id,
        };
    }

    public override void Write(Utf8JsonWriter writer, Quote value, JsonSerializerOptions options) {
        writer.WriteStartObject();

        if (value.State.Value is { } state) {
            writer.WriteString(StateName, state);
        } else {
            writer.WriteNull(StateName);
        }

        if (value.QuotedStatus is { } quotedStatus) {
            writer.WritePropertyName(QuotedStatusName);
            JsonSerializer.Serialize(writer, quotedStatus, StatusInfo(options));
        }

        if (value.QuotedStatusId is { } quotedStatusId) {
            writer.WriteString(QuotedStatusIdName, quotedStatusId);
        } else {
            writer.WriteNull(QuotedStatusIdName);
        }

        writer.WriteEndObject();
    }

    private static JsonTypeInfo<Status> StatusInfo(JsonSerializerOptions options) =>
        (JsonTypeInfo<Status>)options.GetTypeInfo(typeof(Status));
}
