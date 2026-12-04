using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads an ID that a server sends as a string or as a number (a scheduled status's
/// <c>in_reply_to_id</c>, which Mastodon keeps as the number it stored) into a string, and writes
/// it as a string. JSON <c>null</c> reads as null.
/// </summary>
internal sealed class StringOrNumberConverter: JsonConverter<string> {
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number => reader.HasValueSequence
                ? Encoding.UTF8.GetString(reader.ValueSequence.ToArray())
                : Encoding.UTF8.GetString(reader.ValueSpan),
            JsonTokenType.Null => null,
            _ => throw new JsonException($"Expected a string or a number for an ID, found {reader.TokenType}."),
        };

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
