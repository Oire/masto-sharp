using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// An account as the server's moderators see it: the public <see cref="Models.Account"/>, with the
/// user's e-mail address, IP addresses, role and moderation state.
/// </summary>
/// <remarks>
/// A remote account has no user on this server, so its <see cref="Email"/>, <see cref="Ip"/>,
/// <see cref="Locale"/>, <see cref="Role"/>, <see cref="Confirmed"/>, <see cref="Approved"/> and
/// <see cref="Disabled"/> are <see langword="null"/>, and its <see cref="Ips"/> empty.
/// </remarks>
public sealed record AdminAccount {
    /// <summary>Gets the account's ID, the same as <see cref="Models.Account.Id"/>.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the account's username, without the domain.</summary>
    public string Username { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the domain of a remote account, or <see langword="null"/> for a local one.</summary>
    public string? Domain { get; init; }

    /// <summary>Gets when the server first knew the account.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets the user's e-mail address, or <see langword="null"/> for a remote account.</summary>
    public string? Email { get; init; }

    /// <summary>
    /// Gets the IP address the user last signed in from, or <see langword="null"/> when there is
    /// none. Mastodon 3.5 sent an <see cref="AdminIp"/> here, whose address is read.
    /// </summary>
    [JsonConverter(typeof(AdminIpAddressConverter))]
    public string? Ip { get; init; }

    /// <summary>
    /// Gets every IP address the user has signed in from. Empty when there is none, and before
    /// Mastodon 3.5.
    /// </summary>
    public IReadOnlyList<AdminIp> Ips { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the user's locale, such as <c>en</c>, or <see langword="null"/> for a remote account.
    /// </summary>
    public string? Locale { get; init; }

    /// <summary>
    /// Gets why the user asked to join, on a server that approves sign-ups, or
    /// <see langword="null"/> when there is no such text.
    /// </summary>
    public string? InviteRequest { get; init; }

    /// <summary>
    /// Gets the user's role, or <see langword="null"/> for a remote account. Before Mastodon 4.0
    /// the server sent the role's name alone (<c>user</c>, <c>moderator</c> or <c>admin</c>),
    /// which reads as a <see cref="Models.Role"/> with that <see cref="Models.Role.Name"/> and
    /// nothing else.
    /// </summary>
    [JsonConverter(typeof(LegacyRoleConverter))]
    public Role? Role { get; init; }

    /// <summary>
    /// Gets whether the user has confirmed their e-mail address, or <see langword="null"/> for a
    /// remote account.
    /// </summary>
    public bool? Confirmed { get; init; }

    /// <summary>
    /// Gets whether the user's sign-up is approved, or <see langword="null"/> for a remote account.
    /// </summary>
    public bool? Approved { get; init; }

    /// <summary>
    /// Gets whether the user's login is disabled, or <see langword="null"/> for a remote account.
    /// </summary>
    public bool? Disabled { get; init; }

    /// <summary>Gets whether the account's posts are marked sensitive by the moderators. Mastodon 3.3.</summary>
    public bool Sensitized { get; init; }

    /// <summary>Gets whether the account is limited (silenced).</summary>
    public bool Silenced { get; init; }

    /// <summary>Gets whether the account is suspended.</summary>
    public bool Suspended { get; init; }

    /// <summary>Gets the account as everyone sees it.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the ID of the application that created the account, or <see langword="null"/> when
    /// none did.
    /// </summary>
    public string? CreatedByApplicationId { get; init; }

    /// <summary>
    /// Gets the ID of the account that invited the user, or <see langword="null"/> when no one
    /// did.
    /// </summary>
    public string? InvitedByAccountId { get; init; }
}
