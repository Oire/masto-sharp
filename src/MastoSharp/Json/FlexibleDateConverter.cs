using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads the times the servers send, in every form they send them: a full ISO 8601 timestamp
/// (one without an offset read as UTC), a date alone (an account's <c>last_status_at</c>, read as
/// midnight UTC), and Unix seconds as a
/// number or a string (a hashtag's history, a preview card's <c>published_at</c>). Writes an
/// ISO 8601 timestamp. <see cref="MastodonJsonContext"/> registers it for every
/// <see cref="DateTimeOffset"/>, and JSON <c>null</c> reads as null into a
/// <see cref="Nullable{T}"/> one; OAuth's Unix times use <see cref="UnixTimeConverter"/> instead.
/// </summary>
internal sealed class FlexibleDateConverter: JsonConverter<DateTimeOffset> {
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        if (reader.TokenType == JsonTokenType.Number) {
            return reader.TryGetInt64(out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : throw new JsonException("Expected whole Unix seconds for a time.");
        }

        if (reader.TokenType != JsonTokenType.String) {
            throw new JsonException($"Expected a time, found {reader.TokenType}.");
        }

        var text = reader.GetString()!;

        if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var unixSeconds)) {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        }

        // A time without an offset (Pleroma's last_status_at, and any date alone) is UTC, never
        // the local time of the machine reading it, which Utf8JsonReader would assume.
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
            ? time
            : throw new JsonException($"Could not read \"{text}\" as a time.");
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
