namespace Oire.MastoSharp.Models;

/// <summary>
/// A report of an account (and of some of its posts) to the server's moderators: the one an
/// <see cref="NotificationType.AdminReport"/> notification carries, or one the user filed.
/// </summary>
public sealed record Report {
    /// <summary>Gets the report's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether a moderator has acted on the report yet.</summary>
    public bool ActionTaken { get; init; }

    /// <summary>
    /// Gets when a moderator acted on the report, or <see langword="null"/> when none has.
    /// Mastodon 4.0.
    /// </summary>
    public DateTimeOffset? ActionTakenAt { get; init; }

    /// <summary>Gets why the report was filed. Mastodon 4.0.</summary>
    public ReportCategory Category { get; init; }

    /// <summary>Gets the reporter's comment, which may be empty. Mastodon 4.0.</summary>
    public string Comment { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets whether the report was forwarded to the reported account's own server. Mastodon 4.0.
    /// </summary>
    public bool Forwarded { get; init; }

    /// <summary>Gets when the report was filed. Mastodon 4.0.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets the IDs of the posts attached to the report. Empty when there are none.</summary>
    public IReadOnlyList<string> StatusIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the IDs of the collections attached to the report. Empty when there are none.
    /// Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public IReadOnlyList<string> CollectionIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the IDs of the server's rules the report says were broken (see
    /// <see cref="InstanceRule"/>). Empty when there are none.
    /// </summary>
    public IReadOnlyList<string> RuleIds { get; init => field = value ?? []; } = [];

    /// <summary>Gets the reported account. Mastodon 4.0.</summary>
    public Account TargetAccount { get; init => field = value ?? new(); } = new();
}
