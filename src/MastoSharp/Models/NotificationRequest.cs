namespace Oire.MastoSharp.Models;

/// <summary>
/// The notifications from one account that the user's notification policy filtered out, waiting
/// for the user to accept or dismiss them (<see cref="Api.NotificationsApi.GetRequestsAsync"/>).
/// Mastodon 4.3 (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
/// </summary>
public sealed record NotificationRequest {
    /// <summary>Gets the request's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the first of the account's filtered notifications came.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets when the request last changed, such as when another notification was filtered.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Gets the account whose notifications were filtered.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets how many of the account's notifications were filtered. Mastodon sends the number as a
    /// string; it is read as a number.
    /// </summary>
    public int NotificationsCount { get; init; }

    /// <summary>
    /// Gets the latest status among the filtered notifications, or <see langword="null"/> when none of
    /// them carries a status (a follow, say).
    /// </summary>
    public Status? LastStatus { get; init; }
}
