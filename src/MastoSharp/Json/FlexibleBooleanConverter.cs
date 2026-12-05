using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads a flag that a server may echo back as the client sent it: a JSON boolean, or, from a
/// client that posted a form, the string <c>true</c>, <c>false</c>, <c>1</c> or <c>0</c> (a
/// scheduled status's parameters, which Mastodon keeps as they came). Writes a JSON boolean, and
/// JSON <c>null</c> reads as null.
/// </summary>
internal sealed class FlexibleBooleanConverter: JsonConverter<bool?> {
    public override bool HandleNull => true;

    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        ReadValue(ref reader);

    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options) {
        if (value is { } flag) {
            writer.WriteBooleanValue(flag);
        } else {
            writer.WriteNullValue();
        }
    }

    /// <summary>
    /// Reads a flag in any of its forms: a boolean, a number (non-zero is true), or the string
    /// <c>true</c>, <c>false</c>, <c>1</c>, <c>0</c> or empty (null); <c>null</c> reads as null.
    /// </summary>
    internal static bool? ReadValue(ref Utf8JsonReader reader) =>
        reader.TokenType switch {
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.Null => null,
            JsonTokenType.Number when reader.TryGetInt64(out var number) => number != 0,
            JsonTokenType.String => reader.GetString() switch {
                "true" or "1" => true,
                "false" or "0" => false,
                "" => null,
                var text => throw new JsonException($"Could not read \"{text}\" as a boolean."),
            },
            _ => throw new JsonException($"Expected a boolean, found {reader.TokenType}."),
        };
}
