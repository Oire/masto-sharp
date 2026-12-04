using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads and writes a time as Unix seconds where 0 means "never", as OAuth's
/// <c>client_secret_expires_at</c> does: 0 (and <c>null</c>) reads as null, and null writes as 0.
/// </summary>
internal sealed class UnixTimeNeverConverter: JsonConverter<DateTimeOffset?> {
    public override bool HandleNull => true;

    public override DateTimeOffset? Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        UnixTimeConverter.ReadSeconds(ref reader) is { } seconds and not 0
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value?.ToUnixTimeSeconds() ?? 0);
}
