using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Which reports to read, for
/// <see cref="AdminReportsApi.GetAsync(AdminReportParameters?, Paging?, CancellationToken)"/>. A
/// flag is sent only when <see langword="true"/>, and an ID only when it is not
/// <see langword="null"/>.
/// </summary>
/// <remarks>
/// With neither <see cref="Resolved"/> nor <see cref="Unresolved"/> set, Mastodon reads the
/// unresolved reports; with <see cref="Resolved"/> alone, the resolved ones; with both (Mastodon
/// 4.6), all of them.
/// </remarks>
public sealed record AdminReportParameters {
    /// <summary>Gets whether to read the resolved reports (<c>resolved</c>).</summary>
    public bool Resolved { get; init; }

    /// <summary>
    /// Gets whether to read the unresolved reports (<c>unresolved</c>), which, with
    /// <see cref="Resolved"/>, reads every report. Mastodon 4.6, API version 10
    /// (<see cref="Servers.ServerFeature.AdminReportsUnresolvedFilter"/>); an older server reads
    /// only the resolved reports when <see cref="Resolved"/> is set.
    /// </summary>
    public bool Unresolved { get; init; }

    /// <summary>
    /// Gets the ID of the account whose filed reports to read (<c>account_id</c>), or
    /// <see langword="null"/> (the default) for anyone's.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>
    /// Gets the ID of the reported account whose reports to read (<c>target_account_id</c>), or
    /// <see langword="null"/> (the default) for any account's.
    /// </summary>
    public string? TargetAccountId { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Resolved), Resolved ? true : null);
        query.Add(nameof(Unresolved), Unresolved ? true : null);
        query.Add(nameof(AccountId), AccountId);
        query.Add(nameof(TargetAccountId), TargetAccountId);
    }
}
