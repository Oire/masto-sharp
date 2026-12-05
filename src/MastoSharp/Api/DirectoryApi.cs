using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The profile directory: the accounts that chose to be listed, local or known to the server.
/// Mastodon 3.0 (<see cref="ServerFeature.Directory"/>). Reached through
/// <see cref="MastodonClient.Directory"/>.
/// </summary>
public sealed class DirectoryApi {
    private readonly MastodonClient client;

    internal DirectoryApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the profile directory (<c>GET /api/v1/directory</c>). The pages go by
    /// <see cref="DirectoryParameters.Offset"/>, not by the <c>Link</c> header. Needs no token.
    /// </summary>
    /// <param name="parameters">
    /// Which accounts, or <see langword="null"/> (the default) for the server's first page in its
    /// default order.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The accounts; empty past the last page.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<Account>> GetAsync(
        DirectoryParameters? parameters = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);

        return client.Http.GetAsync(
            "/api/v1/directory", query, MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);
    }
}
