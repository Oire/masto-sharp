using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Accounts: the signed-in user's own account, other accounts, and the relationships between
/// them. Reached through <see cref="MastodonClient.Accounts"/>.
/// </summary>
public sealed class AccountsApi {
    private readonly MastodonClient client;

    internal AccountsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the signed-in user's own account (<c>GET /api/v1/accounts/verify_credentials</c>),
    /// which also checks that the token works.
    /// </summary>
    /// <param name="allowNonfunctional">
    /// Whether to return an account that cannot use the API yet (its e-mail not confirmed, or not
    /// approved) instead of refusing it (<c>allow_nonfunctional</c>, sent only when
    /// <see langword="true"/>); its <see cref="CredentialAccount.State"/> then says what the user
    /// must do. Mastodon 5.0 (<see cref="Servers.ServerFeature.AccountState"/>); other servers
    /// ignore it.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user's account.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is missing, expired or revoked.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<CredentialAccount> VerifyCredentialsAsync(
        bool allowNonfunctional = false, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder().Add(nameof(allowNonfunctional), allowNonfunctional ? true : null);

        return client.Http.GetAsync(
            "/api/v1/accounts/verify_credentials", query, MastodonJsonContext.Default.CredentialAccount,
            cancellationToken);
    }

    /// <summary>
    /// Gets a page of an account's posts (<c>GET /api/v1/accounts/:id/statuses</c>), newest first:
    /// the public ones without a token, and those the user may see with one.
    /// </summary>
    /// <param name="accountId">The account's ID.</param>
    /// <param name="parameters">Which posts, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account, or it is suspended.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetStatusesAsync(
        string accountId, AccountStatusesParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        var query = new QueryBuilder();
        parameters?.AddTo(query);
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            $"/api/v1/accounts/{Uri.EscapeDataString(accountId)}/statuses", query,
            MastodonJsonContext.Default.IReadOnlyListStatus, cancellationToken);
    }
}
