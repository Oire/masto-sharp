using System.Globalization;
using System.Net;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Annual reports (Wrapstodon): a summary of the user's year on the server. Mastodon 4.3
/// (<see cref="ServerFeature.AnnualReports"/>), where the server's administrators turn it on.
/// Reached through <see cref="MastodonClient.AnnualReports"/>.
/// </summary>
/// <remarks>
/// Mastodon offers the year's report from 10 to 31 December to users with enough activity in the
/// year. <see cref="Instance.Wrapstodon"/> gives the year of the current campaign, or
/// <see langword="null"/> outside it. From Mastodon 4.6 a client asks for the report's state
/// (<see cref="GetStateAsync"/>), has an eligible one generated (<see cref="GenerateAsync"/>),
/// and reads it once available (<see cref="GetAsync"/>).
/// </remarks>
public sealed class AnnualReportsApi {
    private const string AnnualReportsPath = "/api/v1/annual_reports";

    private readonly MastodonClient client;

    internal AnnualReportsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the user's annual reports that are generated and not yet read
    /// (<c>GET /api/v1/annual_reports</c>), with the accounts and statuses they refer to. Mastodon
    /// 4.3 (<see cref="ServerFeature.AnnualReports"/>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The reports; their lists are empty when there are none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AnnualReportsResults> GetAllAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            AnnualReportsPath, query: null, MastodonJsonContext.Default.AnnualReportsResults, cancellationToken);

    /// <summary>
    /// Gets the user's annual report for a year (<c>GET /api/v1/annual_reports/:year</c>), with the
    /// accounts and statuses it refers to. Mastodon 4.4: <see cref="ServerFeature.AnnualReports"/>
    /// answers for 4.3, which has only <see cref="GetAllAsync"/> and <see cref="MarkReadAsync"/>.
    /// </summary>
    /// <param name="year">The year, such as 2026.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The report, as the one member of <see cref="AnnualReportsResults.Reports"/>, with the accounts
    /// and statuses it refers to.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is zero or negative.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no generated report for that year.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AnnualReportsResults> GetAsync(int year, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            YearPath(year), query: null, MastodonJsonContext.Default.AnnualReportsResults, cancellationToken);

    /// <summary>
    /// Gets where the user's annual report for a year stands
    /// (<c>GET /api/v1/annual_reports/:year/state</c>). Mastodon 4.6, API version 8
    /// (<see cref="ServerFeature.AnnualReportGeneration"/>).
    /// </summary>
    /// <param name="year">The year, such as 2026.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The state: <see cref="AnnualReportState.Available"/>, <see cref="AnnualReportState.Generating"/>,
    /// <see cref="AnnualReportState.Eligible"/>, <see cref="AnnualReportState.Ineligible"/>, or a
    /// value the library does not know, kept as the server sent it.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is zero or negative.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonResponseException">The answer has no state.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<AnnualReportState> GetStateAsync(int year, CancellationToken cancellationToken = default) {
        var wrapped = await client.Http
            .GetAsync(
                YearPath(year) + "/state", query: null, InternalJsonContext.Default.WrappedAnnualReportState,
                cancellationToken)
            .ConfigureAwait(false);

        return wrapped.State.Value is null
            ? throw new MastodonResponseException(
                "The response to GET /api/v1/annual_reports/:year/state has no state.", HttpStatusCode.OK,
                string.Empty, innerException: null)
            : wrapped.State;
    }

    /// <summary>
    /// Asks the server to generate the user's annual report for a year
    /// (<c>POST /api/v1/annual_reports/:year/generate</c>). Mastodon 4.6, API version 8
    /// (<see cref="ServerFeature.AnnualReportGeneration"/>).
    /// </summary>
    /// <param name="year">The year, such as 2026.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// <see langword="true"/> when the server answered 200: there is nothing to wait for, because
    /// the report is already generated, or cannot be (the user is not eligible, or the year is not
    /// the current campaign's), which <see cref="GetStateAsync"/> tells apart;
    /// <see langword="false"/> when it answered 202: the report is being generated, and
    /// <see cref="GetStateAsync"/> says when it is <see cref="AnnualReportState.Available"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is zero or negative.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<bool> GenerateAsync(int year, CancellationToken cancellationToken = default) {
        var status = await client.Http
            .SendForStatusAsync(HttpMethod.Post, YearPath(year) + "/generate", cancellationToken)
            .ConfigureAwait(false);

        return status != HttpStatusCode.Accepted;
    }

    /// <summary>
    /// Marks the user's annual report for a year read (<c>POST /api/v1/annual_reports/:year/read</c>),
    /// so that <see cref="GetAllAsync"/> no longer returns it. Mastodon 4.3
    /// (<see cref="ServerFeature.AnnualReports"/>).
    /// </summary>
    /// <param name="year">The year, such as 2026.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the report is marked read.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="year"/> is zero or negative.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no generated report for that year.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task MarkReadAsync(int year, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Post, YearPath(year) + "/read", query: null, content: null, cancellationToken);

    private static string YearPath(int year) {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(year);

        return $"{AnnualReportsPath}/{year.ToString(CultureInfo.InvariantCulture)}";
    }
}
