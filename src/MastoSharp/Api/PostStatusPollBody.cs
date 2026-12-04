using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>The <c>poll</c> object of <see cref="PostStatusBody"/>, made from <see cref="PollParameters"/>.</summary>
internal sealed record PostStatusPollBody {
    public IReadOnlyList<string> Options { get; init; } = [];

    public long ExpiresIn { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Multiple { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? HideTotals { get; init; }
}
