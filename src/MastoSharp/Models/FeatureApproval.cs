namespace Oire.MastoSharp.Models;

/// <summary>
/// Who may feature an account in a collection, and how that applies to the user making the
/// request. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
/// </summary>
public sealed record FeatureApproval {
    /// <summary>
    /// Gets who is expected to be able to feature the account, accepted without review. Empty
    /// when nobody is.
    /// </summary>
    public IReadOnlyList<ApprovalAudience> Automatic { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets who is expected to be able to feature the account after the account's owner reviews
    /// the request. Empty when nobody is.
    /// </summary>
    public IReadOnlyList<ApprovalAudience> Manual { get; init => field = value ?? []; } = [];

    /// <summary>Gets how the policy applies to the user making the request.</summary>
    public ApprovalOutcome CurrentUser { get; init; }
}
