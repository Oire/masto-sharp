using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>PUT /api/v1/admin/tags/:id</c>, made from <see cref="AdminTagParameters"/>;
/// a null member is left out.
/// </summary>
internal sealed record AdminTagBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DisplayName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Listable { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Trendable { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Usable { get; init; }
}
