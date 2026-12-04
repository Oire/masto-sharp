namespace Oire.MastoSharp.Models;

/// <summary>
/// How many filtered notifications wait for the user (<see cref="NotificationPolicy.Summary"/>).
/// </summary>
public sealed record NotificationPolicySummary {
    /// <summary>
    /// Gets how many accounts have filtered notifications the user has not dismissed: the number of
    /// pending <see cref="NotificationRequest"/>s. Mastodon stops counting at 100.
    /// </summary>
    public int PendingRequestsCount { get; init; }

    /// <summary>
    /// Gets how many filtered notifications the user has not dismissed, from every account. Mastodon
    /// says the number may be inexact.
    /// </summary>
    public int PendingNotificationsCount { get; init; }
}
