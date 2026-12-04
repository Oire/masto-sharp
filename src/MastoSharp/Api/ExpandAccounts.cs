namespace Oire.MastoSharp.Api;

/// <summary>
/// How grouped notifications send the accounts they refer to
/// (<see cref="GroupedNotificationParameters.ExpandAccounts"/>).
/// </summary>
public enum ExpandAccounts {
    /// <summary>
    /// Every account in full, in <see cref="Models.GroupedNotificationsResults.Accounts"/>
    /// (<c>full</c>, the server's default).
    /// </summary>
    Full,

    /// <summary>
    /// The most recent account of each group in full, and the others only in part, in
    /// <see cref="Models.GroupedNotificationsResults.PartialAccounts"/>, as a list of avatars needs
    /// them (<c>partial_avatars</c>): a smaller response.
    /// </summary>
    PartialAvatars,
}
