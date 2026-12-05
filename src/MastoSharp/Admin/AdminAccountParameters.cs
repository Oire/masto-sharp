using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Which accounts to read, for
/// <see cref="AdminAccountsApi.GetAsync(AdminAccountParameters?, Paging?, CancellationToken)"/>
/// (<c>GET /api/v2/admin/accounts</c>). A member left <see langword="null"/>, or an empty list, is
/// not sent; the filters given all apply at once.
/// </summary>
public sealed record AdminAccountParameters {
    /// <summary>
    /// Gets where the accounts are from (<c>origin</c>), or <see langword="null"/> (the default)
    /// for local and remote accounts alike.
    /// </summary>
    public AdminAccountOrigin? Origin { get; init; }

    /// <summary>
    /// Gets the accounts' state (<c>status</c>), such as <see cref="AdminAccountStatus.Pending"/>
    /// for the sign-ups waiting for approval, or <see langword="null"/> (the default) for any.
    /// </summary>
    public AdminAccountStatus? Status { get; init; }

    /// <summary>
    /// Gets the accounts' permissions (<c>permissions</c>), or <see langword="null"/> (the default)
    /// for any.
    /// </summary>
    public AdminAccountPermissions? Permissions { get; init; }

    /// <summary>
    /// Gets the IDs of the roles whose users to read (<c>role_ids[]</c>; see
    /// <see cref="Models.Role.Id"/>). Empty by default, for any role. Mastodon 4.0.
    /// </summary>
    public IReadOnlyList<string> RoleIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the ID of the account that invited the accounts to read (<c>invited_by</c>), or
    /// <see langword="null"/> (the default).
    /// </summary>
    public string? InvitedBy { get; init; }

    /// <summary>Gets a username to search for (<c>username</c>), or <see langword="null"/> (the default).</summary>
    public string? Username { get; init; }

    /// <summary>
    /// Gets a display name to search for (<c>display_name</c>), or <see langword="null"/> (the
    /// default).
    /// </summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// Gets the domain of the remote accounts to read (<c>by_domain</c>), or <see langword="null"/>
    /// (the default).
    /// </summary>
    public string? ByDomain { get; init; }

    /// <summary>
    /// Gets the e-mail address of the user to look up (<c>email</c>), or <see langword="null"/>
    /// (the default).
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// Gets an IP address the users to look up have used (<c>ip</c>), or <see langword="null"/>
    /// (the default).
    /// </summary>
    public string? Ip { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Origin), Origin?.Value);
        query.Add(nameof(Status), Status?.Value);
        query.Add(nameof(Permissions), Permissions?.Value);
        query.AddArray(nameof(RoleIds), RoleIds);
        query.Add(nameof(InvitedBy), InvitedBy);
        query.Add(nameof(Username), Username);
        query.Add(nameof(DisplayName), DisplayName);
        query.Add(nameof(ByDomain), ByDomain);
        query.Add(nameof(Email), Email);
        query.Add(nameof(Ip), Ip);
    }
}
