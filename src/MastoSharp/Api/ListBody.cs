using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/lists</c> and <c>PUT /api/v1/lists/:id</c>, made from
/// <see cref="ListParameters"/>; a null setting is left out.
/// </summary>
internal sealed record ListBody {
    public string Title { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ListRepliesPolicy? RepliesPolicy { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Exclusive { get; init; }
}
