using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Push;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads and writes <see cref="PushAlerts"/> as the wire's object of flags keyed by notification
/// type (<c>{"mention": true, "poll": false}</c>). A flag reads from a JSON boolean, or from the
/// strings and numbers an older server kept as a form sent them (<c>"true"</c>, <c>"0"</c>); a
/// <c>null</c> flag reads as not set.
/// </summary>
internal sealed class PushAlertsConverter: JsonConverter<PushAlerts> {
    public override PushAlerts Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        if (reader.TokenType != JsonTokenType.StartObject) {
            throw new JsonException($"Expected an object of push alerts, found {reader.TokenType}.");
        }

        var flags = new Dictionary<NotificationType, bool>();

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject) {
            var name = reader.GetString()!;
            reader.Read();

            if (FlexibleBooleanConverter.ReadValue(ref reader) is { } flag) {
                flags[new NotificationType(name)] = flag;
            }
        }

        return PushAlerts.FromWire(flags);
    }

    public override void Write(Utf8JsonWriter writer, PushAlerts value, JsonSerializerOptions options) {
        writer.WriteStartObject();

        foreach (var (name, flag) in value.ToWire()) {
            writer.WriteBoolean(name, flag);
        }

        writer.WriteEndObject();
    }
}
