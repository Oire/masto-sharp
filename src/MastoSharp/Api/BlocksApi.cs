using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The accounts the user blocks. Blocking and unblocking one is <see cref="AccountsApi.BlockAsync"/>
/// and <see cref="AccountsApi.UnblockAsync"/>; whether an account blocks the user is
/// <see cref="Relationship.BlockedBy"/>, since no server lists who blocks the user. Reached through
/// <see cref="MastodonClient.Blocks"/>.
/// </summary>
public sealed class BlocksApi {
    private readonly MastodonClient client;

    internal BlocksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the accounts the user blocks (<c>GET /api/v1/blocks</c>), the latest block
    /// first.
    /// </summary>
    /// <remarks>
    /// The pages go by the blocks' own IDs, which the server does not show, not the accounts' IDs:
    /// take the next page from <see cref="Page{T}.Next"/>.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts; empty when the user blocks none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            "/api/v1/blocks", query, MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);
    }
}
