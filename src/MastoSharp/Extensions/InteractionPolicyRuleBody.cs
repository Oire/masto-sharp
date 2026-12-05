namespace Oire.MastoSharp.Extensions;

/// <summary>
/// One rule of <see cref="InteractionPolicyBody"/>, made from <see cref="InteractionPolicyRule"/>,
/// with each list under both its names, so that GoToSocial reads it before 0.20 and after 0.21.
/// </summary>
internal sealed record InteractionPolicyRuleBody {
    public required IReadOnlyList<InteractionPolicyValue> AutomaticApproval { get; init; }

    public required IReadOnlyList<InteractionPolicyValue> ManualApproval { get; init; }

    public required IReadOnlyList<InteractionPolicyValue> Always { get; init; }

    public required IReadOnlyList<InteractionPolicyValue> WithApproval { get; init; }
}
