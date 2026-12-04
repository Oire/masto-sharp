namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of <c>GET /api/v1/annual_reports/:year/state</c> (<c>{"state": "available"}</c>),
/// which the client unwraps into the state alone.
/// </summary>
internal sealed record WrappedAnnualReportState {
    /// <summary>Gets the state, or one without a value when the server sent none.</summary>
    public AnnualReportState State { get; init; }
}
