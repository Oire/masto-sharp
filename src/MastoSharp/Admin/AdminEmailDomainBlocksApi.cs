using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The e-mail domains no one may sign up with (<c>/api/v1/admin/email_domain_blocks</c>), reached
/// through <see cref="AdminApi.EmailDomainBlocks"/>. Mastodon 4.0
/// (<see cref="Servers.ServerFeature.AdminEmailDomainBlocks"/>).
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminReadEmailDomainBlocks"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteEmailDomainBlocks"/> (or
/// <see cref="Auth.OAuthScopes.AdminWrite"/>), granted to a user whose role may manage blocks; a
/// user without the permission gets a <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminEmailDomainBlocksApi {
    private const string EmailDomainBlocksPath = "/api/v1/admin/email_domain_blocks";

    private readonly MastodonClient client;

    internal AdminEmailDomainBlocksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the blocked e-mail domains (<c>GET /api/v1/admin/email_domain_blocks</c>),
    /// the newest first. Needs <see cref="Auth.OAuthScopes.AdminReadEmailDomainBlocks"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// blocks by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of blocks.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminEmailDomainBlock>> GetAsync(
        Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            EmailDomainBlocksPath, query, MastodonJsonContext.Default.IReadOnlyListAdminEmailDomainBlock,
            cancellationToken);
    }

    /// <summary>
    /// Gets one blocked e-mail domain (<c>GET /api/v1/admin/email_domain_blocks/:id</c>). Mastodon
    /// 4.1. Needs <see cref="Auth.OAuthScopes.AdminReadEmailDomainBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The block.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminEmailDomainBlock> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            BlockPath(id), query: null, MastodonJsonContext.Default.AdminEmailDomainBlock, cancellationToken);

    /// <summary>
    /// Blocks sign-ups with an e-mail domain (<c>POST /api/v1/admin/email_domain_blocks</c>).
    /// Needs <see cref="Auth.OAuthScopes.AdminWriteEmailDomainBlocks"/>.
    /// </summary>
    /// <param name="domain">The e-mail domain to block (<c>domain</c>).</param>
    /// <param name="allowWithApproval">
    /// Whether a sign-up with the domain waits for a moderator's approval rather than being
    /// refused (<c>allow_with_approval</c>, sent only when <see langword="true"/>). Mastodon 4.3;
    /// an older server refuses such sign-ups.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new block.</returns>
    /// <exception cref="ArgumentException"><paramref name="domain"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the domain, as when it is not a valid domain or is blocked already.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminEmailDomainBlock> CreateAsync(
        string domain, bool allowWithApproval = false, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(domain);
        var body = new AdminDomainBody { Domain = domain, AllowWithApproval = allowWithApproval ? true : null };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, EmailDomainBlocksPath, body, InternalJsonContext.Default.AdminDomainBody,
            MastodonJsonContext.Default.AdminEmailDomainBlock, cancellationToken);
    }

    /// <summary>
    /// Lifts the block on an e-mail domain (<c>DELETE /api/v1/admin/email_domain_blocks/:id</c>).
    /// Needs <see cref="Auth.OAuthScopes.AdminWriteEmailDomainBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the block is lifted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, BlockPath(id), query: null, content: null, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string BlockPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{EmailDomainBlocksPath}/{Uri.EscapeDataString(id)}";
    }
}
