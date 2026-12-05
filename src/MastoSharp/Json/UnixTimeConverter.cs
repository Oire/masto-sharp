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
    // DateTimeOffset.MinValue and MaxValue in Unix seconds, the range FromUnixTimeSeconds accepts.
    private const long MinSeconds = -62_135_596_800;
    private const long MaxSeconds = 253_402_300_799;

    public override bool HandleNull => true;

    public override DateTimeOffset? Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        ReadSeconds(ref reader) is { } seconds ? FromSeconds(seconds) : null;

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options) {
        if (value is { } time) {
            writer.WriteNumberValue(time.ToUnixTimeSeconds());
        } else {
            writer.WriteNullValue();
        }
    }

    /// <summary>
    /// Turns Unix seconds into a time, refusing a value outside <see cref="DateTimeOffset"/>'s range
    /// (a time in milliseconds, say) with a <see cref="JsonException"/>, as every other unreadable
    /// value is refused.
    /// </summary>
    internal static DateTimeOffset FromSeconds(long seconds) =>
        seconds is >= MinSeconds and <= MaxSeconds
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : throw new JsonException(string.Create(
                CultureInfo.InvariantCulture, $"Unix time {seconds} is outside the range of a time."));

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
