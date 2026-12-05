namespace Oire.MastoSharp.Models;

/// <summary>
/// The part of an account that a list of avatars needs, which grouped notifications send in
/// <see cref="GroupedNotificationsResults.PartialAccounts"/> when asked for
/// <see cref="Api.ExpandAccounts.PartialAvatars"/>. Mastodon 4.3
/// (<see cref="Servers.ServerFeature.GroupedNotifications"/>).
/// </summary>
public sealed record PartialAccountWithAvatar {
    /// <summary>
    /// Gets the account's ID on this server: a string, not always a number.
    /// </summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the handle as this server writes it: the username for a local account,
    /// <c>username@domain</c> for a remote one.
    /// </summary>
    public string Acct { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the profile's web page, or <see langword="null"/> when the server gave
    /// none.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>Gets the address of the avatar image.</summary>
    public string Avatar { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of a still version of the avatar: the same as <see cref="Avatar"/> unless
    /// that is animated.
    /// </summary>
    public string AvatarStatic { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the avatar's description, for screen readers, or <see langword="null"/> when there is
    /// none. Mastodon 4.6.
    /// </summary>
    public string? AvatarDescription { get; init; }

    /// <summary>Gets whether the account approves each follow request by hand.</summary>
    public bool Locked { get; init; }

    /// <summary>Gets whether the account is automated (a bot).</summary>
    public bool Bot { get; init; }
}
