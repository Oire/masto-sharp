using Oire.MastoSharp.Http;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which notification groups to read, and how, for <see cref="GroupedNotificationsApi.GetAsync"/>.
/// An empty list is not sent, <see cref="IncludeFiltered"/> only when <see langword="true"/>, and
/// <see cref="ExpandAccounts"/> only when set.
/// </summary>
public sealed record GroupedNotificationParameters {
    /// <summary>
    /// Gets the types to read, all others left out (<c>types[]</c>). Empty by default, for every
    /// type.
    /// </summary>
    public IReadOnlyList<NotificationType> Types { get; init => field = value ?? []; } = [];

    /// <summary>Gets the types to leave out (<c>exclude_types[]</c>). Empty by default.</summary>
    public IReadOnlyList<NotificationType> ExcludeTypes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the types the client can show grouped (<c>grouped_types[]</c>); notifications of
    /// other types come one per group. Empty by default, for every type the server groups (in
    /// Mastodon 4.4, favorites, follows, reblogs and sign-ups).
    /// </summary>
    public IReadOnlyList<NotificationType> GroupedTypes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the ID of the account whose notifications alone to read (<c>account_id</c>), or
    /// <see langword="null"/> (the default) for every account's.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>
    /// Gets how to send the accounts the groups refer to (<c>expand_accounts</c>), or
    /// <see langword="null"/> (the default) for the server's default, every account in full.
    /// </summary>
    public ExpandAccounts? ExpandAccounts { get; init; }

    /// <summary>
    /// Gets whether to include the notifications the user's notification policy filtered out
    /// (<c>include_filtered</c>).
    /// </summary>
    public bool IncludeFiltered { get; init; }

    /// <summary>
    /// Gets the types the client can show (<c>supported_types[]</c>). When it is not empty, a group
    /// of another type comes with a <see cref="NotificationGroup.Fallback"/> to show in its place,
    /// where the server has one. Empty by default, for no fallback. Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
    /// </summary>
    public IReadOnlyList<NotificationType> SupportedTypes { get; init => field = value ?? []; } = [];

    internal void AddTo(QueryBuilder query) {
        query.AddArray(nameof(Types), Types);
        query.AddArray(nameof(ExcludeTypes), ExcludeTypes);
        query.AddArray(nameof(GroupedTypes), GroupedTypes);
        query.Add(nameof(AccountId), AccountId);
        query.Add(
            nameof(ExpandAccounts),
            ExpandAccounts is { } expand ? QueryBuilder.WireName(expand.ToString()) : null);
        query.Add(nameof(IncludeFiltered), IncludeFiltered ? true : null);
        query.AddArray(nameof(SupportedTypes), SupportedTypes);
    }
}
