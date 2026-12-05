using System.Text.Json.Serialization;
using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// An interaction policy as the library sends it (on posting, and in
/// <see cref="DefaultInteractionPoliciesBody"/>), made from <see cref="InteractionPolicy"/>.
/// </summary>
internal sealed record InteractionPolicyBody {
    [JsonPropertyName(WireNames.CanFavorite)]
    public required InteractionPolicyRuleBody CanFavorite { get; init; }

    public required InteractionPolicyRuleBody CanReply { get; init; }

    public required InteractionPolicyRuleBody CanReblog { get; init; }
}
