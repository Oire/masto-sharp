namespace Oire.MastoSharp.Extensions;

/// <summary>
/// The JSON body of <c>PATCH /api/v1/interaction_policies/defaults</c>, made from
/// <see cref="DefaultInteractionPolicies"/>. A null member is sent as <c>null</c>, which puts the
/// server's own default back for that visibility, as leaving it out does.
/// </summary>
internal sealed record DefaultInteractionPoliciesBody {
    public InteractionPolicyBody? Direct { get; init; }

    public InteractionPolicyBody? Private { get; init; }

    public InteractionPolicyBody? Unlisted { get; init; }

    public InteractionPolicyBody? Public { get; init; }
}
