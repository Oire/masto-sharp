using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The reports filed with the server, as its moderators handle them (<c>/api/v1/admin/reports</c>),
/// reached through <see cref="AdminApi.Reports"/>. Mastodon 2.9.1
/// (<see cref="Servers.ServerFeature.AdminReports"/>). Filing a report is
/// <see cref="MastodonClient.Reports"/>.
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminReadReports"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteReports"/> (or <see cref="Auth.OAuthScopes.AdminWrite"/>),
/// granted to a user whose role may manage reports; a user without the permission gets a
/// <see cref="MastodonForbiddenException"/>. Acting against the reported account is
/// <see cref="AdminAccountsApi.ActAsync"/> with <see cref="AdminAccountActionParameters.ReportId"/>.
/// </remarks>
public sealed class AdminReportsApi {
    private const string ReportsPath = "/api/v1/admin/reports";

    private readonly MastodonClient client;

    internal AdminReportsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the reports (<c>GET /api/v1/admin/reports</c>), newest first: the unresolved
    /// ones unless <paramref name="parameters"/> says otherwise. Needs
    /// <see cref="Auth.OAuthScopes.AdminReadReports"/>.
    /// </summary>
    /// <param name="parameters">
    /// Which reports, or <see langword="null"/> (the default) for the unresolved ones.
    /// </param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// reports by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of reports.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminReport>> GetAsync(
        AdminReportParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            ReportsPath, query, MastodonJsonContext.Default.IReadOnlyListAdminReport, cancellationToken);
    }

    /// <summary>
    /// Gets one report (<c>GET /api/v1/admin/reports/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminReadReports"/>.
    /// </summary>
    /// <param name="id">The report's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such report.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminReport> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(ReportPath(id), query: null, MastodonJsonContext.Default.AdminReport, cancellationToken);

    /// <summary>
    /// Changes a report's category and the rules it names (<c>PUT /api/v1/admin/reports/:id</c>).
    /// Mastodon 3.5. Needs <see cref="Auth.OAuthScopes.AdminWriteReports"/>.
    /// </summary>
    /// <param name="id">The report's ID.</param>
    /// <param name="category">
    /// The report's new category (<c>category</c>), or <see langword="null"/> (the default) to
    /// leave it.
    /// </param>
    /// <param name="ruleIds">
    /// The IDs of the server's rules the report names (<c>rule_ids</c>), for a
    /// <see cref="ReportCategory.Violation"/>, or <see langword="null"/> (the default) to leave
    /// them. An empty list is sent, which removes them.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report as it now is.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or one of <paramref name="ruleIds"/> is null or empty.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such report.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminReport> UpdateAsync(
        string id, ReportCategory? category = null, IReadOnlyList<string>? ruleIds = null,
        CancellationToken cancellationToken = default) {
        var path = ReportPath(id);

        if (ruleIds?.Any(string.IsNullOrEmpty) == true) {
            throw new ArgumentException("A rule ID is null or empty.", nameof(ruleIds));
        }

        var body = new AdminReportUpdateBody {
            Category = category is { Value: not null } ? category : null,
            RuleIds = ruleIds,
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, body, InternalJsonContext.Default.AdminReportUpdateBody,
            MastodonJsonContext.Default.AdminReport, cancellationToken);
    }

    /// <summary>
    /// Assigns a report to the user (<c>POST /api/v1/admin/reports/:id/assign_to_self</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteReports"/>.
    /// </summary>
    /// <param name="id">The report's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report, assigned to the user.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such report.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminReport> AssignToSelfAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "assign_to_self", cancellationToken);

    /// <summary>
    /// Assigns a report to no one (<c>POST /api/v1/admin/reports/:id/unassign</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteReports"/>.
    /// </summary>
    /// <param name="id">The report's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report, assigned to no one.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such report.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminReport> UnassignAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "unassign", cancellationToken);

    /// <summary>
    /// Resolves a report with no further action (<c>POST /api/v1/admin/reports/:id/resolve</c>).
    /// Needs <see cref="Auth.OAuthScopes.AdminWriteReports"/>.
    /// </summary>
    /// <param name="id">The report's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report, resolved.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such report.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminReport> ResolveAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "resolve", cancellationToken);

    /// <summary>
    /// Reopens a resolved report (<c>POST /api/v1/admin/reports/:id/reopen</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteReports"/>.
    /// </summary>
    /// <param name="id">The report's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report, unresolved again.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage reports.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such report.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminReport> ReopenAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "reopen", cancellationToken);

    private Task<AdminReport> PostAsync(string id, string action, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, $"{ReportPath(id)}/{action}", query: null, content: null,
            MastodonJsonContext.Default.AdminReport, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string ReportPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{ReportsPath}/{Uri.EscapeDataString(id)}";
    }
}
