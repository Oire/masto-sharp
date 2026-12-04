using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v2/filters</c> and <c>PUT /api/v2/filters/:id</c>, made from
/// <see cref="FilterParameters"/>; a null member is left out, and <c>expires_in</c> is written as
/// <see cref="FilterExpiry"/> says.
/// </summary>
internal sealed record FilterBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Title { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<FilterContext>? Context { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FilterAction? FilterAction { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement ExpiresIn { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<FilterKeywordBody>? KeywordsAttributes { get; init; }
}
