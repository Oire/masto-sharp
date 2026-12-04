using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The server's accounts as its moderators see them (<c>/api/v1/admin/accounts</c>), reached
/// through <see cref="AdminApi.Accounts"/>. Mastodon 2.9.1
/// (<see cref="Servers.ServerFeature.AdminAccounts"/>).
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminReadAccounts"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteAccounts"/> (or <see cref="Auth.OAuthScopes.AdminWrite"/>),
/// granted to a user whose role may manage users; a user without the permission gets a
/// <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminAccountsApi {
    private const string AccountsPath = "/api/v1/admin/accounts";

    private readonly MastodonClient client;

    internal AdminAccountsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the server's accounts (<c>GET /api/v2/admin/accounts</c>), newest first.
    /// Mastodon 3.5 (<see cref="Servers.ServerFeature.AdminAccountsV2"/>); on an older server,
    /// <see cref="GetLegacyAsync"/>. Needs <see cref="Auth.OAuthScopes.AdminReadAccounts"/>.
    /// </summary>
    /// <param name="parameters">Which accounts, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// accounts by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage users.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminAccount>> GetAsync(
        AdminAccountParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            "/api/v2/admin/accounts", query, MastodonJsonContext.Default.IReadOnlyListAdminAccount, cancellationToken);
    }

    /// <summary>
    /// Gets a page of the server's accounts through the older list (<c>GET /api/v1/admin/accounts</c>),
    /// for a server before Mastodon 3.5 (<see cref="Servers.ServerFeature.AdminAccountsV2"/>
    /// unsupported); newer servers have <see cref="GetAsync"/>. Needs
    /// <see cref="Auth.OAuthScopes.AdminReadAccounts"/>.
    /// </summary>
    /// <param name="parameters">Which accounts, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// accounts by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage users.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminAccount>> GetLegacyAsync(
        AdminLegacyAccountParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            AccountsPath, query, MastodonJsonContext.Default.IReadOnlyListAdminAccount, cancellationToken);
    }

    /// <summary>
    /// Gets one account (<c>GET /api/v1/admin/accounts/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminReadAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage users.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(AccountPath(id), query: null, MastodonJsonContext.Default.AdminAccount, cancellationToken);

    /// <summary>
    /// Approves a sign-up waiting for approval (<c>POST /api/v1/admin/accounts/:id/approve</c>).
    /// Needs <see cref="Auth.OAuthScopes.AdminWriteAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account, approved.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">
    /// The user may not manage users, or the account is not waiting for approval.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> ApproveAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "approve", cancellationToken);

    /// <summary>
    /// Rejects a sign-up waiting for approval, deleting it
    /// (<c>POST /api/v1/admin/accounts/:id/reject</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account as it was rejected.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">
    /// The user may not manage users, or the account is not waiting for approval.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> RejectAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "reject", cancellationToken);

    /// <summary>
    /// Deletes the data of a suspended account for good (<c>DELETE /api/v1/admin/accounts/:id</c>).
    /// Mastodon 3.3. Needs <see cref="Auth.OAuthScopes.AdminWriteAccounts"/> and a role that may
    /// delete user data.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account whose data is being deleted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">
    /// The user may not delete user data, or the account is not suspended or is already deleted.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, AccountPath(id), query: null, content: null, MastodonJsonContext.Default.AdminAccount,
            cancellationToken);

    /// <summary>
    /// Acts against an account (<c>POST /api/v1/admin/accounts/:id/action</c>): warns it, marks
    /// its posts sensitive, disables its login, limits it or suspends it. The server logs the
    /// action and resolves the account's open reports. Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteAccounts"/> and a role that may manage users and
    /// reports.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="parameters">What to do, and what to tell the user.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has acted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or the action's <see cref="AdminAccountActionParameters.Type"/>
    /// has no value.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The user may not act against the account.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account or report.</exception>
    /// <exception cref="MastodonValidationException">The server does not know the action.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task ActAsync(
        string id, AdminAccountActionParameters parameters, CancellationToken cancellationToken = default) {
        var path = AccountPath(id) + "/action";
        ArgumentNullException.ThrowIfNull(parameters);

        if (string.IsNullOrEmpty(parameters.Type.Value)) {
            throw new ArgumentException("An account action needs its type.", nameof(parameters));
        }

        var content = MastodonHttp.CreateJsonContent(
            parameters.ToBody(), InternalJsonContext.Default.AdminAccountActionBody);

        return client.Http.SendAsync(HttpMethod.Post, path, query: null, content, cancellationToken);
    }

    /// <summary>
    /// Enables the login of a local account a moderator disabled
    /// (<c>POST /api/v1/admin/accounts/:id/enable</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account, enabled (or already so).</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage users.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> EnableAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "enable", cancellationToken);

    /// <summary>
    /// Lifts the limit on an account (<c>POST /api/v1/admin/accounts/:id/unsilence</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account, no longer limited (or already so).</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage users.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> UnsilenceAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "unsilence", cancellationToken);

    /// <summary>
    /// Lifts an account's suspension (<c>POST /api/v1/admin/accounts/:id/unsuspend</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account, no longer suspended.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">
    /// The user may not manage users, or the account is not suspended.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> UnsuspendAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "unsuspend", cancellationToken);

    /// <summary>
    /// Stops marking an account's posts sensitive (<c>POST /api/v1/admin/accounts/:id/unsensitive</c>).
    /// Mastodon 3.3. Needs <see cref="Auth.OAuthScopes.AdminWriteAccounts"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account, no longer marked sensitive (or already so).</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage users.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminAccount> UnsensitiveAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "unsensitive", cancellationToken);

    private Task<AdminAccount> PostAsync(string id, string action, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, $"{AccountPath(id)}/{action}", query: null, content: null,
            MastodonJsonContext.Default.AdminAccount, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string AccountPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{AccountsPath}/{Uri.EscapeDataString(id)}";
    }
}
