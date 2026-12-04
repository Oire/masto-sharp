using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>PATCH /api/v2/notifications/policy</c>, made from
/// <see cref="NotificationPolicyParameters"/>; a null setting is left out.
/// </summary>
internal sealed record NotificationPolicyBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NotificationPolicyValue? ForNotFollowing { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NotificationPolicyValue? ForNotFollowers { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NotificationPolicyValue? ForNewAccounts { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NotificationPolicyValue? ForPrivateMentions { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NotificationPolicyValue? ForLimitedAccounts { get; init; }
}
