using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The e-mail addresses no one may sign up with, kept as hashes of their canonical forms
/// (<c>/api/v1/admin/canonical_email_blocks</c>), reached through
/// <see cref="AdminApi.CanonicalEmailBlocks"/>. Mastodon 4.0
/// (<see cref="Servers.ServerFeature.AdminCanonicalEmailBlocks"/>).
/// </summary>
/// <remarks>
/// Reading and testing need <see cref="Auth.OAuthScopes.AdminReadCanonicalEmailBlocks"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteCanonicalEmailBlocks"/> (or
/// <see cref="Auth.OAuthScopes.AdminWrite"/>), granted to a user whose role may manage blocks; a
/// user without the permission gets a <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminCanonicalEmailBlocksApi {
    private const string CanonicalEmailBlocksPath = "/api/v1/admin/canonical_email_blocks";

    private readonly MastodonClient client;

    internal AdminCanonicalEmailBlocksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the blocked addresses (<c>GET /api/v1/admin/canonical_email_blocks</c>), the
    /// newest first. Needs <see cref="Auth.OAuthScopes.AdminReadCanonicalEmailBlocks"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// blocks by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of blocks.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminCanonicalEmailBlock>> GetAsync(
        Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            CanonicalEmailBlocksPath, query, MastodonJsonContext.Default.IReadOnlyListAdminCanonicalEmailBlock,
            cancellationToken);
    }

    /// <summary>
    /// Gets one blocked address (<c>GET /api/v1/admin/canonical_email_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminReadCanonicalEmailBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The block.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminCanonicalEmailBlock> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            BlockPath(id), query: null, MastodonJsonContext.Default.AdminCanonicalEmailBlock, cancellationToken);

    /// <summary>
    /// Finds the blocks that cover an e-mail address
    /// (<c>POST /api/v1/admin/canonical_email_blocks/test</c>): the server puts the address in its
    /// canonical form, hashes it, and returns the blocks with that hash. Needs
    /// <see cref="Auth.OAuthScopes.AdminReadCanonicalEmailBlocks"/>.
    /// </summary>
    /// <param name="email">The e-mail address to test (<c>email</c>).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The blocks that cover the address; empty when none does.</returns>
    /// <exception cref="ArgumentException"><paramref name="email"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<AdminCanonicalEmailBlock>> TestAsync(
        string email, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(email);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, CanonicalEmailBlocksPath + "/test", new AdminCanonicalEmailBlockBody { Email = email },
            InternalJsonContext.Default.AdminCanonicalEmailBlockBody,
            MastodonJsonContext.Default.IReadOnlyListAdminCanonicalEmailBlock, cancellationToken);
    }

    /// <summary>
    /// Blocks sign-ups with an e-mail address and every spelling of it that reaches the same mailbox
    /// (<c>POST /api/v1/admin/canonical_email_blocks</c>, with <c>email</c>); the server keeps only
    /// the hash of its canonical form. Needs <see cref="Auth.OAuthScopes.AdminWriteCanonicalEmailBlocks"/>.
    /// </summary>
    /// <param name="email">The e-mail address to block.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new block.</returns>
    /// <exception cref="ArgumentException"><paramref name="email"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonValidationException">The address is blocked already.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminCanonicalEmailBlock> CreateAsync(string email, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(email);

        return PostBlockAsync(new AdminCanonicalEmailBlockBody { Email = email }, cancellationToken);
    }

    /// <summary>
    /// Blocks sign-ups with the e-mail address whose canonical form has the given hash
    /// (<c>POST /api/v1/admin/canonical_email_blocks</c>, with <c>canonical_email_hash</c>), as
    /// another block's <see cref="AdminCanonicalEmailBlock.CanonicalEmailHash"/> gives it. Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteCanonicalEmailBlocks"/>.
    /// </summary>
    /// <param name="canonicalEmailHash">The SHA-256 hash of the canonical address, in hexadecimal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new block.</returns>
    /// <exception cref="ArgumentException"><paramref name="canonicalEmailHash"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonValidationException">The hash is blocked already.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminCanonicalEmailBlock> CreateFromHashAsync(
        string canonicalEmailHash, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(canonicalEmailHash);

        return PostBlockAsync(
            new AdminCanonicalEmailBlockBody { CanonicalEmailHash = canonicalEmailHash }, cancellationToken);
    }

    /// <summary>
    /// Lifts the block on an e-mail address (<c>DELETE /api/v1/admin/canonical_email_blocks/:id</c>).
    /// Needs <see cref="Auth.OAuthScopes.AdminWriteCanonicalEmailBlocks"/>.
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

    private Task<AdminCanonicalEmailBlock> PostBlockAsync(
        AdminCanonicalEmailBlockBody body, CancellationToken cancellationToken) =>
        client.Http.SendJsonAsync(
            HttpMethod.Post, CanonicalEmailBlocksPath, body, InternalJsonContext.Default.AdminCanonicalEmailBlockBody,
            MastodonJsonContext.Default.AdminCanonicalEmailBlock, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string BlockPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{CanonicalEmailBlocksPath}/{Uri.EscapeDataString(id)}";
    }
}
