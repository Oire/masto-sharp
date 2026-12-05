using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Which accounts to read, for
/// <see cref="AdminAccountsApi.GetLegacyAsync(AdminLegacyAccountParameters?, Paging?, CancellationToken)"/>
/// (<c>GET /api/v1/admin/accounts</c>). A flag is sent only when <see langword="true"/>, and a
/// string only when it is not <see langword="null"/>; the filters given all apply at once.
/// </summary>
public sealed record AdminLegacyAccountParameters {
    /// <summary>Gets whether to read only accounts on this server (<c>local</c>).</summary>
    public bool Local { get; init; }

    /// <summary>Gets whether to read only accounts on other servers (<c>remote</c>).</summary>
    public bool Remote { get; init; }

    /// <summary>Gets whether to read only accounts in good standing (<c>active</c>).</summary>
    public bool Active { get; init; }

    /// <summary>Gets whether to read only sign-ups waiting for approval (<c>pending</c>).</summary>
    public bool Pending { get; init; }

    /// <summary>Gets whether to read only accounts whose login is disabled (<c>disabled</c>).</summary>
    public bool Disabled { get; init; }

    /// <summary>Gets whether to read only limited accounts (<c>silenced</c>).</summary>
    public bool Silenced { get; init; }

    /// <summary>Gets whether to read only suspended accounts (<c>suspended</c>).</summary>
    public bool Suspended { get; init; }

    /// <summary>
    /// Gets whether to read only accounts whose posts are marked sensitive (<c>sensitized</c>).
    /// Mastodon 3.3.
    /// </summary>
    public bool Sensitized { get; init; }

    /// <summary>Gets whether to read only staff accounts (<c>staff</c>).</summary>
    public bool Staff { get; init; }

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
        query.Add(nameof(Local), Local ? true : null);
        query.Add(nameof(Remote), Remote ? true : null);
        query.Add(nameof(Active), Active ? true : null);
        query.Add(nameof(Pending), Pending ? true : null);
        query.Add(nameof(Disabled), Disabled ? true : null);
        query.Add(nameof(Silenced), Silenced ? true : null);
        query.Add(nameof(Suspended), Suspended ? true : null);
        query.Add(nameof(Sensitized), Sensitized ? true : null);
        query.Add(nameof(Staff), Staff ? true : null);
        query.Add(nameof(Username), Username);
        query.Add(nameof(DisplayName), DisplayName);
        query.Add(nameof(ByDomain), ByDomain);
        query.Add(nameof(Email), Email);
        query.Add(nameof(Ip), Ip);
    }
}
