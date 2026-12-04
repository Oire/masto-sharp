using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A keyword in a filter's JSON body: an entry of <c>keywords_attributes</c> in
/// <c>POST /api/v2/filters</c> and <c>PUT /api/v2/filters/:id</c>, made from
/// <see cref="FilterKeywordParameters"/>, and the whole body of the keyword methods. A null member
/// is left out.
/// </summary>
internal sealed record FilterKeywordBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Id { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Keyword { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? WholeWord { get; init; }

    // Rails' nested attributes mark an entry for removal with _destroy, which the naming policy
    // cannot produce from a C# name.
    [JsonPropertyName("_destroy")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Destroy { get; init; }
}
