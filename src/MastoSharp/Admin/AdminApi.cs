namespace Oire.MastoSharp.Admin;

/// <summary>
/// The moderation (admin) API, for the server's moderators and administrators, reached through
/// <see cref="MastodonClient.Admin"/>. Each group needs a token with its <c>admin:</c> scope
/// (<see cref="Auth.OAuthScopes.AdminRead"/>, <see cref="Auth.OAuthScopes.AdminWrite"/> or a
/// narrower one), granted to a user whose role has the permission; a user without it gets a
/// <see cref="MastodonForbiddenException"/>.
/// </summary>
public sealed class AdminApi {
    internal AdminApi(MastodonClient client) {
        Accounts = new AdminAccountsApi(client);
        Reports = new AdminReportsApi(client);
    }

    /// <summary>
    /// Gets the admin accounts API: the server's accounts as moderators see them, approving and
    /// rejecting sign-ups, acting against an account and undoing it. Mastodon 2.9.1
    /// (<see cref="Servers.ServerFeature.AdminAccounts"/>).
    /// </summary>
    public AdminAccountsApi Accounts { get; }

    /// <summary>
    /// Gets the admin reports API: the reports filed with the server, assigning, resolving and
    /// reopening them. Mastodon 2.9.1 (<see cref="Servers.ServerFeature.AdminReports"/>).
    /// </summary>
    public AdminReportsApi Reports { get; }
}
