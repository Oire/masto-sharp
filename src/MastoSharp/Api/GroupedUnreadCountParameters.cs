using Oire.MastoSharp.Http;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which unread notification groups to count, for
/// <see cref="GroupedNotificationsApi.GetUnreadCountAsync"/>. An empty list is not sent.
/// </summary>
public sealed record GroupedUnreadCountParameters {
    /// <summary>
    /// Gets the most to count (<c>limit</c>), or <see langword="null"/> (the default) for the
    /// server's default, 100 on Mastodon; Mastodon counts up to 1000.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>Gets the types to count, all others left out (<c>types[]</c>). Empty by default.</summary>
    public IReadOnlyList<NotificationType> Types { get; init => field = value ?? []; } = [];

    /// <summary>Gets the types not to count (<c>exclude_types[]</c>). Empty by default.</summary>
    public IReadOnlyList<NotificationType> ExcludeTypes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the ID of the account whose notifications alone to count (<c>account_id</c>), or
    /// <see langword="null"/> (the default) for every account's.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>
    /// Gets the types the client shows grouped (<c>grouped_types[]</c>), as in
    /// <see cref="GroupedNotificationParameters.GroupedTypes"/>, so the count matches the groups the
    /// client reads. Empty by default, for every type the server groups.
    /// </summary>
    public IReadOnlyList<NotificationType> GroupedTypes { get; init => field = value ?? []; } = [];

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Limit), Limit);
        query.AddArray(nameof(Types), Types);
        query.AddArray(nameof(ExcludeTypes), ExcludeTypes);
        query.Add(nameof(AccountId), AccountId);
        query.AddArray(nameof(GroupedTypes), GroupedTypes);
    }
}
