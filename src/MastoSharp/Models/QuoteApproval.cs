namespace Oire.MastoSharp.Models;

/// <summary>
/// Who may quote a status, and how that applies to the user making the request. Mastodon 4.5
/// (<see cref="Servers.ServerFeature.QuotesWrite"/>).
/// </summary>
public sealed record QuoteApproval {
    /// <summary>
    /// Gets who is expected to be able to quote the status, accepted without review. Empty when
    /// nobody is.
    /// </summary>
    public IReadOnlyList<ApprovalAudience> Automatic { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets who is expected to be able to quote the status after the author reviews the quote.
    /// Empty when nobody is.
    /// </summary>
    public IReadOnlyList<ApprovalAudience> Manual { get; init => field = value ?? []; } = [];

    /// <summary>Gets how the policy applies to the user making the request.</summary>
    public ApprovalOutcome CurrentUser { get; init; }
}
