using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The accounts the user mutes. Muting and unmuting one is <see cref="AccountsApi.MuteAsync"/>
/// and <see cref="AccountsApi.UnmuteAsync"/>; no server tells the user who mutes them. Reached
/// through <see cref="MastodonClient.Mutes"/>.
/// </summary>
public sealed class MutesApi {
    private readonly MastodonClient client;

    internal MutesApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the accounts the user mutes (<c>GET /api/v1/mutes</c>), the latest mute
    /// first, each with when its mute ends.
    /// </summary>
    /// <remarks>
    /// The pages go by the mutes' own IDs, which the server does not show, not the accounts' IDs:
    /// take the next page from <see cref="Page{T}.Next"/>.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts; empty when the user mutes none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<MutedAccount>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            "/api/v1/mutes", query, MastodonJsonContext.Default.IReadOnlyListMutedAccount, cancellationToken);
    }
}
