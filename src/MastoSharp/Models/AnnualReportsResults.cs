using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The user's annual reports, with the accounts and statuses they refer to by ID. Mastodon 4.3
/// (<see cref="Servers.ServerFeature.AnnualReports"/>).
/// </summary>
public sealed record AnnualReportsResults {
    /// <summary>Gets the reports. Empty when there are none.</summary>
    [JsonPropertyName("annual_reports")]
    public IReadOnlyList<AnnualReport> Reports { get; init => field = value ?? []; } = [];

    /// <summary>Gets the accounts the reports refer to. Empty when there are none.</summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the statuses the reports refer to, such as the user's most boosted one. Empty when
    /// there are none.
    /// </summary>
    public IReadOnlyList<Status> Statuses { get; init => field = value ?? []; } = [];
}
