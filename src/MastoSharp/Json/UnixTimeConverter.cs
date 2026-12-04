using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads and writes a time as Unix seconds, as OAuth's responses carry it (<c>created_at</c> on a
/// token). A number in a string reads too; JSON <c>null</c> reads as null and null writes as
/// <c>null</c>. <see cref="UnixTimeNeverConverter"/> is the variant where 0 means "never".
/// </summary>
internal sealed class UnixTimeConverter: JsonConverter<DateTimeOffset?> {
    public override bool HandleNull => true;

    public override DateTimeOffset? Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        ReadSeconds(ref reader) is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options) {
        if (value is { } time) {
            writer.WriteNumberValue(time.ToUnixTimeSeconds());
        } else {
            writer.WriteNullValue();
        }
    }

    /// <summary>Reads Unix seconds from a number, a string of digits or <c>null</c>.</summary>
    internal static long? ReadSeconds(ref Utf8JsonReader reader) => reader.TokenType switch {
        JsonTokenType.Null => null,
        JsonTokenType.Number when reader.TryGetInt64(out var seconds) => seconds,
        JsonTokenType.String when long.TryParse(
                reader.GetString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seconds)
            => seconds,
        _ => throw new JsonException($"Expected Unix seconds, found {reader.TokenType}."),
    };
}
