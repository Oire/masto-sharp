using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Reports: telling the server's moderators about an account, and the posts of it that break the
/// server's rules. Reached through <see cref="MastodonClient.Reports"/>. Handling reports, for
/// moderators, is the admin API.
/// </summary>
public sealed class ReportsApi {
    private readonly MastodonClient client;

    internal ReportsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Files a report (<c>POST /api/v1/reports</c>).
    /// </summary>
    /// <param name="parameters">The account reported, and what the report says.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report filed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// The account ID is empty, or one of the status, collection or rule IDs is null or empty.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the report, such as a <see cref="ReportCategory.Violation"/> without
    /// rule IDs, or rule IDs the server does not have.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Report> CreateAsync(ReportParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        if (string.IsNullOrEmpty(parameters.AccountId)) {
            throw new ArgumentException("A report needs the ID of the account reported.", nameof(parameters));
        }

        if (HasEmptyId(parameters.StatusIds) || HasEmptyId(parameters.CollectionIds) || HasEmptyId(parameters.RuleIds)) {
            throw new ArgumentException("A status, collection or rule ID is null or empty.", nameof(parameters));
        }

        return client.Http.SendJsonAsync(
            HttpMethod.Post, "/api/v1/reports", parameters.ToBody(), InternalJsonContext.Default.ReportBody,
            MastodonJsonContext.Default.Report, cancellationToken);
    }

    private static bool HasEmptyId(IReadOnlyList<string>? ids) => ids?.Any(string.IsNullOrEmpty) == true;
}
