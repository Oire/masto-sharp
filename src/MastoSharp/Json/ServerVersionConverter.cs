using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads and writes a <see cref="ServerVersion"/> as its text, so that a
/// <see cref="ServerInfo"/> a caller keeps round-trips.
/// </summary>
internal sealed class ServerVersionConverter: JsonConverter<ServerVersion> {
    public override ServerVersion? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        if (reader.TokenType != JsonTokenType.String) {
            throw new JsonException($"Expected a version string, found {reader.TokenType}.");
        }

        var text = reader.GetString();

        return ServerVersion.TryParse(text, out var version)
            ? version
            : throw new JsonException($"Could not read \"{text}\" as a version.");
    }

    public override void Write(Utf8JsonWriter writer, ServerVersion value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
