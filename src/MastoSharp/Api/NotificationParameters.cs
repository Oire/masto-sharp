using Oire.MastoSharp.Http;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which notifications to read, for
/// <see cref="NotificationsApi.GetAsync(NotificationParameters?, Paging?, CancellationToken)"/>. An
/// empty list is not sent, and <see cref="IncludeFiltered"/> only when <see langword="true"/>.
/// </summary>
public sealed record NotificationParameters {
    /// <summary>
    /// Gets the types to read, all others left out (<c>types[]</c>; a mentions view, say, with
    /// <see cref="NotificationType.Mention"/>). Empty by default, for every type. Mastodon 3.5.
    /// </summary>
    public IReadOnlyList<NotificationType> Types { get; init => field = value ?? []; } = [];

    /// <summary>Gets the types to leave out (<c>exclude_types[]</c>). Empty by default.</summary>
    public IReadOnlyList<NotificationType> ExcludeTypes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the ID of the account whose notifications alone to read (<c>account_id</c>), or
    /// <see langword="null"/> (the default) for every account's.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>
    /// Gets whether to include the notifications the user's notification policy filtered out
    /// (<c>include_filtered</c>). Mastodon 4.3 (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    public bool IncludeFiltered { get; init; }

    /// <summary>
    /// Gets the types the client can show (<c>supported_types[]</c>). When it is not empty, a
    /// notification of another type comes with a <see cref="Notification.Fallback"/> to show in its
    /// place, where the server has one. Empty by default, for no fallback. Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
    /// </summary>
    public IReadOnlyList<NotificationType> SupportedTypes { get; init => field = value ?? []; } = [];

    internal void AddTo(QueryBuilder query) {
        query.AddArray(nameof(Types), Types);
        query.AddArray(nameof(ExcludeTypes), ExcludeTypes);
        query.Add(nameof(AccountId), AccountId);
        query.Add(nameof(IncludeFiltered), IncludeFiltered ? true : null);
        query.AddArray(nameof(SupportedTypes), SupportedTypes);
    }
}
