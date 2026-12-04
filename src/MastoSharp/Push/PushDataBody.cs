using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Push;

/// <summary>
/// The <c>data</c> object of a push subscription's body: the alerts and the policy, each left out
/// when not given.
/// </summary>
internal sealed record PushDataBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PushAlerts? Alerts { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PushPolicy? Policy { get; init; }

    /// <summary>
    /// Makes the object, leaving out alerts with no flag to send and a policy without a value;
    /// <see langword="null"/> when nothing is left.
    /// </summary>
    public static PushDataBody? Create(PushAlerts? alerts, PushPolicy? policy) {
        var sentAlerts = alerts is not null && alerts.ToWire().Any() ? alerts : null;
        var sentPolicy = policy is { Value: not null } ? policy : null;

        return sentAlerts is null && sentPolicy is null ? null : new() { Alerts = sentAlerts, Policy = sentPolicy };
    }
}
