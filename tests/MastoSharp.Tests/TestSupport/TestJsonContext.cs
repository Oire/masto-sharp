using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// The types the tests read through the request pipeline before the library registers a list
/// type of its own, with <c>MastodonJsonContext</c>'s options.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    NumberHandling = JsonNumberHandling.AllowReadingFromString)]
[JsonSerializable(typeof(IReadOnlyList<ValidationErrorDetail>))]
internal sealed partial class TestJsonContext: JsonSerializerContext;
