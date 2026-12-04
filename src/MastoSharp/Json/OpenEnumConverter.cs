using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads and writes an open enum as its wire string, keeping a value the library does not know
/// (Akkoma's <c>local</c> visibility, say) so that it round-trips. JSON <c>null</c> reads as the
/// default instance, whose <see cref="IOpenEnum{TSelf}.Value"/> is null, and writes back as
/// <c>null</c>.
/// </summary>
/// <typeparam name="T">The open enum type.</typeparam>
internal sealed class OpenEnumConverter<T>: JsonConverter<T> where T : struct, IOpenEnum<T> {
    public override bool HandleNull => true;

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch {
            JsonTokenType.String => T.FromValue(reader.GetString()!),
            JsonTokenType.Null => default,
            _ => throw new JsonException($"Expected a string for {typeof(T).Name}, found {reader.TokenType}."),
        };

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) {
        if (value.Value is null) {
            writer.WriteNullValue();
        } else {
            writer.WriteStringValue(value.Value);
        }
    }
}
