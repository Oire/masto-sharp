using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The changes to the user's notification policy, for <see cref="NotificationsApi.UpdatePolicyAsync"/>.
/// A setting left <see langword="null"/> is not sent, and stays as it is; so is one whose value is
/// <see langword="null"/>.
/// </summary>
public sealed record NotificationPolicyParameters {
    /// <summary>
    /// Gets what to do with notifications from accounts the user does not follow
    /// (<c>for_not_following</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public NotificationPolicyValue? ForNotFollowing { get; init; }

    /// <summary>
    /// Gets what to do with notifications from accounts that do not follow the user
    /// (<c>for_not_followers</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public NotificationPolicyValue? ForNotFollowers { get; init; }

    /// <summary>
    /// Gets what to do with notifications from accounts created in the past 30 days
    /// (<c>for_new_accounts</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public NotificationPolicyValue? ForNewAccounts { get; init; }

    /// <summary>
    /// Gets what to do with private mentions the user did not ask for
    /// (<c>for_private_mentions</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public NotificationPolicyValue? ForPrivateMentions { get; init; }

    /// <summary>
    /// Gets what to do with notifications from accounts a moderator has limited
    /// (<c>for_limited_accounts</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public NotificationPolicyValue? ForLimitedAccounts { get; init; }

    internal NotificationPolicyBody ToBody() => new() {
        ForNotFollowing = WithValue(ForNotFollowing),
        ForNotFollowers = WithValue(ForNotFollowers),
        ForNewAccounts = WithValue(ForNewAccounts),
        ForPrivateMentions = WithValue(ForPrivateMentions),
        ForLimitedAccounts = WithValue(ForLimitedAccounts),
    };

    private static NotificationPolicyValue? WithValue(NotificationPolicyValue? value) =>
        value is { Value: not null } ? value : null;
}
