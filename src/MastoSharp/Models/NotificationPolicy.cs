namespace Oire.MastoSharp.Models;

/// <summary>
/// The user's notification policy: which notifications are shown, which are filtered into
/// <see cref="NotificationRequest"/>s, and which are dropped
/// (<see cref="Api.NotificationsApi.GetPolicyAsync"/>). Mastodon 4.3
/// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
/// </summary>
/// <remarks>
/// Each setting is <see cref="NotificationPolicyValue.Accept"/>,
/// <see cref="NotificationPolicyValue.Filter"/> or <see cref="NotificationPolicyValue.Drop"/>; its
/// value is <see langword="null"/> when the server sent none.
/// </remarks>
public sealed record NotificationPolicy {
    /// <summary>Gets what happens to notifications from accounts the user does not follow.</summary>
    public NotificationPolicyValue ForNotFollowing { get; init; }

    /// <summary>Gets what happens to notifications from accounts that do not follow the user.</summary>
    public NotificationPolicyValue ForNotFollowers { get; init; }

    /// <summary>Gets what happens to notifications from accounts created in the past 30 days.</summary>
    public NotificationPolicyValue ForNewAccounts { get; init; }

    /// <summary>
    /// Gets what happens to private mentions the user did not ask for. Replies in a conversation the
    /// user started, and mentions from accounts the user follows, are always shown.
    /// </summary>
    public NotificationPolicyValue ForPrivateMentions { get; init; }

    /// <summary>Gets what happens to notifications from accounts a moderator has limited.</summary>
    public NotificationPolicyValue ForLimitedAccounts { get; init; }

    /// <summary>
    /// Gets how many filtered notifications wait for the user; zeros when the server sent no summary.
    /// </summary>
    public NotificationPolicySummary Summary { get; init => field = value ?? new(); } = new();
}
