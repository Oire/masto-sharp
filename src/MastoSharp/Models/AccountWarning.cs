namespace Oire.MastoSharp.Models;

/// <summary>
/// A moderator's warning to the user, or an action a moderator took against the user's account,
/// on a <see cref="NotificationType.ModerationWarning"/> notification. Mastodon 4.3.
/// </summary>
public sealed record AccountWarning {
    /// <summary>Gets the warning's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets what the moderator did to the account.</summary>
    public AccountWarningAction Action { get; init; }

    /// <summary>Gets the moderator's message to the user, which may be empty.</summary>
    public string Text { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the IDs of the posts the warning is about. With
    /// <see cref="AccountWarningAction.MarkStatusesAsSensitive"/> or
    /// <see cref="AccountWarningAction.DeleteStatuses"/>, these are the posts it affected; deleted
    /// posts can no longer be read, whatever becomes of an appeal. Empty when there are none.
    /// </summary>
    public IReadOnlyList<string> StatusIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the account the moderator acted on; on a notification, always the user's own.
    /// </summary>
    public Account TargetAccount { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the user's appeal, or <see langword="null"/> when there is none.</summary>
    public Appeal? Appeal { get; init; }

    /// <summary>Gets when the moderator acted.</summary>
    public DateTimeOffset CreatedAt { get; init; }
}
