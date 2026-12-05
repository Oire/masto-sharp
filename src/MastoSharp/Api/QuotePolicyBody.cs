using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>The JSON body that sets a status's quote policy (<c>{"quote_approval_policy": …}</c>).</summary>
internal sealed record QuotePolicyBody {
    public QuoteApprovalPolicy QuoteApprovalPolicy { get; init; }
}
