using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The domains a server in limited federation mode federates with
/// (<c>/api/v1/admin/domain_allows</c>), reached through <see cref="AdminApi.DomainAllows"/>.
/// Mastodon 4.0 (<see cref="Servers.ServerFeature.AdminDomainAllows"/>). The list matters only on a
/// server that federates with the domains it allows and no others; any other server uses
/// <see cref="AdminApi.DomainBlocks"/>.
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminReadDomainAllows"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteDomainAllows"/> (or <see cref="Auth.OAuthScopes.AdminWrite"/>),
/// granted to a user whose role may manage federation; a user without the permission gets a
/// <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminDomainAllowsApi {
    private const string DomainAllowsPath = "/api/v1/admin/domain_allows";

    private readonly MastodonClient client;

    internal AdminDomainAllowsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the allowed domains (<c>GET /api/v1/admin/domain_allows</c>), the newest
    /// first. Needs <see cref="Auth.OAuthScopes.AdminReadDomainAllows"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// domains by default, and at most 500.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of allowed domains.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminDomainAllow>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            DomainAllowsPath, query, MastodonJsonContext.Default.IReadOnlyListAdminDomainAllow, cancellationToken);
    }

    /// <summary>
    /// Gets one allowed domain (<c>GET /api/v1/admin/domain_allows/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminReadDomainAllows"/>.
    /// </summary>
    /// <param name="id">The allow's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The allowed domain.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such allow.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminDomainAllow> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            AllowPath(id), query: null, MastodonJsonContext.Default.AdminDomainAllow, cancellationToken);

    /// <summary>
    /// Allows a domain to federate (<c>POST /api/v1/admin/domain_allows</c>); a domain already
    /// allowed is returned as it is. Needs <see cref="Auth.OAuthScopes.AdminWriteDomainAllows"/>.
    /// </summary>
    /// <param name="domain">The domain to allow (<c>domain</c>).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The allowed domain.</returns>
    /// <exception cref="ArgumentException"><paramref name="domain"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonValidationException">The server refused the domain.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminDomainAllow> CreateAsync(string domain, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(domain);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, DomainAllowsPath, new AdminDomainBody { Domain = domain },
            InternalJsonContext.Default.AdminDomainBody, MastodonJsonContext.Default.AdminDomainAllow,
            cancellationToken);
    }

    /// <summary>
    /// Stops allowing a domain to federate (<c>DELETE /api/v1/admin/domain_allows/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteDomainAllows"/>.
    /// </summary>
    /// <param name="id">The allow's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the domain is no longer allowed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage federation.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such allow.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, AllowPath(id), query: null, content: null, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string AllowPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{DomainAllowsPath}/{Uri.EscapeDataString(id)}";
    }
}
