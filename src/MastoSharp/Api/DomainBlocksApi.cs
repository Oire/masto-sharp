using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The servers the user blocks: their public posts and notifications are hidden from the user,
/// and their accounts can no longer follow the user. Reached through
/// <see cref="MastodonClient.DomainBlocks"/>. The servers the user's own server blocks are
/// <see cref="InstanceApi.GetDomainBlocksAsync"/>.
/// </summary>
public sealed class DomainBlocksApi {
    private const string DomainBlocksPath = "/api/v1/domain_blocks";

    private readonly MastodonClient client;

    internal DomainBlocksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the domains the user blocks (<c>GET /api/v1/domain_blocks</c>).
    /// </summary>
    /// <remarks>
    /// The pages go by the blocks' own IDs, which the server does not show: take the next page
    /// from <see cref="Page{T}.Next"/>.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// domains by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of domains, such as <c>example.net</c>; empty when the user blocks none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<string>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            DomainBlocksPath, query, MastodonJsonContext.Default.IReadOnlyListString, cancellationToken);
    }

    /// <summary>
    /// Blocks a domain (<c>POST /api/v1/domain_blocks</c>): its public posts and notifications are
    /// hidden, the user's followers there are removed, and its accounts can no longer follow the
    /// user. The accounts there the user follows stay followed. Blocking a domain already
    /// blocked succeeds.
    /// </summary>
    /// <param name="domain">The domain, such as <c>example.net</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the domain is blocked.</returns>
    /// <exception cref="ArgumentException"><paramref name="domain"/> is empty or white space.</exception>
    /// <exception cref="MastodonValidationException">The server refused the domain, such as one with a space.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task BlockAsync(string domain, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, domain, cancellationToken);

    /// <summary>
    /// Unblocks a domain (<c>DELETE /api/v1/domain_blocks</c>). Unblocking a domain that is not
    /// blocked succeeds.
    /// </summary>
    /// <param name="domain">The domain, such as <c>example.net</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the domain is unblocked.</returns>
    /// <exception cref="ArgumentException"><paramref name="domain"/> is empty or white space.</exception>
    /// <exception cref="MastodonValidationException">The server refused the domain, such as one with a space.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task UnblockAsync(string domain, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, domain, cancellationToken);

    // Both methods' parameter is named domain, so the exception names the caller's parameter.
    private Task SendAsync(HttpMethod method, string domain, CancellationToken cancellationToken) {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        var content = MastodonHttp.CreateJsonContent(
            new DomainBlockBody { Domain = domain }, InternalJsonContext.Default.DomainBlockBody);

        return client.Http.SendAsync(method, DomainBlocksPath, query: null, content, cancellationToken);
    }
}
