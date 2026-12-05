using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Push;

/// <summary>
/// The JSON body of <c>POST /api/v1/push/subscription</c>, made from
/// <see cref="PushSubscriptionParameters"/>; <see cref="Data"/> is left out when there is none.
/// </summary>
internal sealed record PushSubscriptionBody {
    public required PushEndpointBody Subscription { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PushDataBody? Data { get; init; }
}
