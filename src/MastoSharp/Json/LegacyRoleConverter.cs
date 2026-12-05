using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Json;

/// <summary>
/// Reads <c>Admin::Account.role</c>: a <see cref="Role"/> object, or, before Mastodon 4.0, the
/// role's name alone (<c>user</c>, <c>moderator</c> or <c>admin</c>), which becomes a
/// <see cref="Role"/> with that name. Writes the object.
/// </summary>
internal sealed class LegacyRoleConverter: JsonConverter<Role> {
    public override Role? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
            ? new Role { Name = reader.GetString() ?? string.Empty }
            : JsonSerializer.Deserialize(ref reader, MastodonJsonContext.Default.Role);

    public override void Write(Utf8JsonWriter writer, Role value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, MastodonJsonContext.Default.Role);
}
