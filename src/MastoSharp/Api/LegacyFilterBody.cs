using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/filters</c> and <c>PUT /api/v1/filters/:id</c>, made from
/// <see cref="LegacyFilterParameters"/>; a null flag is left out, and <c>expires_in</c> is written
/// as <see cref="FilterExpiry"/> says.
/// </summary>
internal sealed record LegacyFilterBody {
    public string Phrase { get; init; } = string.Empty;

    public IReadOnlyList<FilterContext> Context { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Irreversible { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? WholeWord { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement ExpiresIn { get; init; }
}
