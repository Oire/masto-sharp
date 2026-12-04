using System.Text.Json.Serialization;
using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Json;

/// <summary>
/// The source-generated JSON context for the library's internal wire types, such as the body of
/// an error response, which never reach a caller. They cannot be in the public
/// <see cref="MastodonJsonContext"/>, whose generated properties are public. Its options are the
/// same.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    NumberHandling = JsonNumberHandling.AllowReadingFromString,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    Converters = [typeof(FlexibleDateConverter)])]
[JsonSerializable(typeof(ErrorResponse))]
internal sealed partial class InternalJsonContext: JsonSerializerContext;
