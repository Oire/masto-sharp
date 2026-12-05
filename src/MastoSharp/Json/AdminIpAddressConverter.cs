using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads <c>Admin::Account.ip</c>: a string, or, from Mastodon 3.5, which sent it by mistake, an
/// <c>Admin::Ip</c> object whose <c>ip</c> member is read. Writes a string, and JSON
/// <c>null</c> reads as null.
/// </summary>
internal sealed class AdminIpAddressConverter: JsonConverter<string> {
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        switch (reader.TokenType) {
            case JsonTokenType.String:
                return reader.GetString();
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.StartObject:
                using (var document = JsonDocument.ParseValue(ref reader)) {
                    return document.RootElement.TryGetProperty("ip", out var ip) && ip.ValueKind == JsonValueKind.String
                        ? ip.GetString()
                        : null;
                }
            default:
                throw new JsonException($"Expected an IP address, found {reader.TokenType}.");
        }
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
