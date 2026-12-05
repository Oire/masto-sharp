using System.Text.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A user's annual report (Wrapstodon) for one year: a summary of the year's activity. Mastodon
/// 4.3 (<see cref="Servers.ServerFeature.AnnualReports"/>).
/// </summary>
public sealed record AnnualReport {
    /// <summary>Gets the year the report covers.</summary>
    public int Year { get; init; }

    /// <summary>Gets the ID of the account the report is for.</summary>
    public string AccountId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the version of the shape of <see cref="Data"/>, which changes from one version to the
    /// next.
    /// </summary>
    public int SchemaVersion { get; init; }

    /// <summary>
    /// Gets the address of the report's public page, or <see langword="null"/> when the user has
    /// not shared it.
    /// </summary>
    public string? ShareUrl { get; init; }

    /// <summary>
    /// Gets the report itself, as the server sent it, or <see langword="null"/> when it sent none.
    /// </summary>
    /// <remarks>
    /// Its shape changes with <see cref="SchemaVersion"/> and is not documented member by member,
    /// so the library passes it on unread for the caller to read. On Mastodon it holds such
    /// members as the user's <c>archetype</c>, a <c>time_series</c> of each month's statuses and
    /// followers, the <c>top_hashtags</c>, and the IDs of the <c>top_statuses</c>, which
    /// <see cref="AnnualReportsResults.Statuses"/> holds in full. It serializes through
    /// <see cref="Json.MastodonJsonContext"/> unchanged.
    /// </remarks>
    public JsonElement? Data {
        get;
        init => field = value is { ValueKind: JsonValueKind.Undefined or JsonValueKind.Null } ? null : value;
    }
}
