using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Push;

/// <summary>
/// The <c>subscription</c> object of <see cref="PushSubscriptionBody"/>: the endpoint, the keys,
/// and <c>standard</c>, sent only when true.
/// </summary>
internal sealed record PushEndpointBody {
    public required string Endpoint { get; init; }

    public required PushKeysBody Keys { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Standard { get; init; }
}
