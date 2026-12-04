using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Json;

/// <summary>
/// The source-generated JSON context for every model and request body the library reads and
/// writes. It is public so that a caller can serialize and deserialize the models (for a cache,
/// say) without reflection, which keeps a trimmed or NativeAOT application working.
/// </summary>
/// <remarks>
/// Its naming policy turns the models' PascalCase properties into Mastodon's snake_case
/// (<c>SpoilerText</c> is <c>spoiler_text</c>); numbers are also read from strings, as some
/// servers send them; members the models do not know are ignored.
/// </remarks>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    NumberHandling = JsonNumberHandling.AllowReadingFromString,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip)]
[JsonSerializable(typeof(ValidationErrorDetail))]
public sealed partial class MastodonJsonContext: JsonSerializerContext;
