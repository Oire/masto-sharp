using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/accounts/:id/follow</c>, made from
/// <see cref="FollowParameters"/>; a null member is left out.
/// </summary>
internal sealed record FollowBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Reblogs { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Notify { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Languages { get; init; }
}
