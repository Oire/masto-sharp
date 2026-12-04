using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The domains the server limits or refuses to federate with (<c>/api/v1/admin/domain_blocks</c>),
/// reached through <see cref="AdminApi.DomainBlocks"/>. Mastodon 4.0
/// (<see cref="Servers.ServerFeature.AdminDomainBlocks"/>). A server that federates only with the
/// domains it allows uses <see cref="AdminApi.DomainAllows"/> instead.
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminReadDomainBlocks"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteDomainBlocks"/> (or <see cref="Auth.OAuthScopes.AdminWrite"/>),
/// granted to a user whose role may manage federation; a user without the permission gets a
/// <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminDomainBlocksApi {
    private const string DomainBlocksPath = "/api/v1/admin/domain_blocks";

    private readonly MastodonClient client;

    internal AdminDomainBlocksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the blocked domains (<c>GET /api/v1/admin/domain_blocks</c>), the newest
    /// first. Needs <see cref="Auth.OAuthScopes.AdminReadDomainBlocks"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// blocks by default, and at most 500.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of blocks.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminDomainBlock>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            DomainBlocksPath, query, MastodonJsonContext.Default.IReadOnlyListAdminDomainBlock, cancellationToken);
    }

    /// <summary>
    /// Gets one blocked domain (<c>GET /api/v1/admin/domain_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminReadDomainBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The block.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminDomainBlock> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            BlockPath(id), query: null, MastodonJsonContext.Default.AdminDomainBlock, cancellationToken);

    /// <summary>
    /// Blocks a domain and its subdomains (<c>POST /api/v1/admin/domain_blocks</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteDomainBlocks"/>.
    /// </summary>
    /// <param name="domain">The domain to block (<c>domain</c>).</param>
    /// <param name="parameters">
    /// How the block works, or <see langword="null"/> (the default) for the server's defaults: a
    /// <see cref="Models.DomainBlockSeverity.Silence"/> that refuses neither media nor reports.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new block.</returns>
    /// <exception cref="ArgumentException"><paramref name="domain"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the block, as when a block as strict or stricter covers the domain
    /// already.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminDomainBlock> CreateAsync(
        string domain, AdminDomainBlockParameters? parameters = null, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(domain);
        var body = (parameters ?? new AdminDomainBlockParameters()).ToBody(domain);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, DomainBlocksPath, body, InternalJsonContext.Default.AdminDomainBlockBody,
            MastodonJsonContext.Default.AdminDomainBlock, cancellationToken);
    }

    /// <summary>
    /// Changes how a domain block works (<c>PUT /api/v1/admin/domain_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteDomainBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="parameters">What to change; what is left <see langword="null"/> stays.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The block as it now is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminDomainBlock> UpdateAsync(
        string id, AdminDomainBlockParameters parameters, CancellationToken cancellationToken = default) {
        var path = BlockPath(id);
        ArgumentNullException.ThrowIfNull(parameters);

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, parameters.ToBody(domain: null), InternalJsonContext.Default.AdminDomainBlockBody,
            MastodonJsonContext.Default.AdminDomainBlock, cancellationToken);
    }

    /// <summary>
    /// Lifts a domain block (<c>DELETE /api/v1/admin/domain_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteDomainBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the block is lifted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, BlockPath(id), query: null, content: null, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string BlockPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{DomainBlocksPath}/{Uri.EscapeDataString(id)}";
    }
}
