using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Where the user's annual report for a year stands (<see cref="Api.AnnualReportsApi.GetStateAsync"/>).
/// Mastodon 4.6, API version 8 (<see cref="Servers.ServerFeature.AnnualReportGeneration"/>). An
/// open set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>available</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<AnnualReportState>))]
public readonly record struct AnnualReportState(string? Value): IOpenEnum<AnnualReportState> {
    /// <summary>
    /// The report is ready to read, through <see cref="Api.AnnualReportsApi.GetAsync"/>.
    /// </summary>
    public static AnnualReportState Available { get; } = new("available");

    /// <summary>The server is generating the report; ask again later.</summary>
    public static AnnualReportState Generating { get; } = new("generating");

    /// <summary>
    /// The user may have a report, which <see cref="Api.AnnualReportsApi.GenerateAsync"/> starts.
    /// </summary>
    public static AnnualReportState Eligible { get; } = new("eligible");

    /// <summary>
    /// The user cannot have a report for the year, such as one without enough activity in it.
    /// </summary>
    public static AnnualReportState Ineligible { get; } = new("ineligible");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AnnualReportState IOpenEnum<AnnualReportState>.FromValue(string value) => new(value);
}
