using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The ranges of IP addresses whose sign-ups, or all access, the server limits
/// (<c>/api/v1/admin/ip_blocks</c>), reached through <see cref="AdminApi.IpBlocks"/>. Mastodon 4.0
/// (<see cref="Servers.ServerFeature.AdminIpBlocks"/>).
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminReadIpBlocks"/> (or
/// <see cref="Auth.OAuthScopes.AdminRead"/>), and changing needs
/// <see cref="Auth.OAuthScopes.AdminWriteIpBlocks"/> (or <see cref="Auth.OAuthScopes.AdminWrite"/>),
/// granted to a user whose role may manage blocks; a user without the permission gets a
/// <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminIpBlocksApi {
    private const string IpBlocksPath = "/api/v1/admin/ip_blocks";

    private readonly MastodonClient client;

    internal AdminIpBlocksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the blocked ranges (<c>GET /api/v1/admin/ip_blocks</c>), the newest first.
    /// Needs <see cref="Auth.OAuthScopes.AdminReadIpBlocks"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// blocks by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of blocks.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminIpBlock>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            IpBlocksPath, query, MastodonJsonContext.Default.IReadOnlyListAdminIpBlock, cancellationToken);
    }

    /// <summary>
    /// Gets one blocked range (<c>GET /api/v1/admin/ip_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminReadIpBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The block.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminIpBlock> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(BlockPath(id), query: null, MastodonJsonContext.Default.AdminIpBlock, cancellationToken);

    /// <summary>
    /// Blocks a range of IP addresses (<c>POST /api/v1/admin/ip_blocks</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteIpBlocks"/>.
    /// </summary>
    /// <param name="ip">
    /// The range to block (<c>ip</c>), an address with or without its prefix length
    /// (<c>192.0.2.0/24</c>; an address alone is that address).
    /// </param>
    /// <param name="severity">What the block does (<c>severity</c>).</param>
    /// <param name="comment">
    /// The moderators' reason for the block (<c>comment</c>), or <see langword="null"/> (the
    /// default) for none.
    /// </param>
    /// <param name="expiresIn">
    /// How long the block lasts (<c>expires_in</c>, sent in whole seconds, a fraction of a second
    /// dropped), or <see langword="null"/> (the default) for a block that does not end.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new block.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="ip"/> is empty, or <paramref name="severity"/> has no value.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="expiresIn"/> is shorter than one second.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the block, as when the range is blocked already.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminIpBlock> CreateAsync(
        string ip, AdminIpBlockSeverity severity, string? comment = null, TimeSpan? expiresIn = null,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(ip);

        if (string.IsNullOrEmpty(severity.Value)) {
            throw new ArgumentException("An IP block needs its severity.", nameof(severity));
        }

        var body = new AdminIpBlockBody {
            Ip = ip,
            Severity = severity,
            Comment = comment,
            ExpiresIn = Seconds(expiresIn, nameof(expiresIn)),
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, IpBlocksPath, body, InternalJsonContext.Default.AdminIpBlockBody,
            MastodonJsonContext.Default.AdminIpBlock, cancellationToken);
    }

    /// <summary>
    /// Changes an IP block (<c>PUT /api/v1/admin/ip_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteIpBlocks"/>.
    /// </summary>
    /// <param name="id">The block's ID.</param>
    /// <param name="parameters">What to change; what is left <see langword="null"/> stays.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The block as it now is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The <see cref="AdminIpBlockParameters.ExpiresIn"/> of <paramref name="parameters"/> is shorter
    /// than one second.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage blocks.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such block.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminIpBlock> UpdateAsync(
        string id, AdminIpBlockParameters parameters, CancellationToken cancellationToken = default) {
        var path = BlockPath(id);
        ArgumentNullException.ThrowIfNull(parameters);

        var body = new AdminIpBlockBody {
            Ip = parameters.Ip,
            Severity = parameters.Severity is { Value: not null } ? parameters.Severity : null,
            Comment = parameters.Comment,
            ExpiresIn = Seconds(parameters.ExpiresIn, nameof(parameters)),
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, body, InternalJsonContext.Default.AdminIpBlockBody,
            MastodonJsonContext.Default.AdminIpBlock, cancellationToken);
    }

    /// <summary>
    /// Lifts an IP block (<c>DELETE /api/v1/admin/ip_blocks/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminWriteIpBlocks"/>.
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

    // Mastodon reads 0 seconds as a block that ends at once, so a shorter duration is refused.
    private static long? Seconds(TimeSpan? duration, string paramName) =>
        duration is { } length && length < TimeSpan.FromSeconds(1)
            ? throw new ArgumentOutOfRangeException(
                paramName, length, "An IP block lasts at least one second; leave the duration null for no end.")
            : (long?)duration?.TotalSeconds;

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string BlockPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{IpBlocksPath}/{Uri.EscapeDataString(id)}";
    }
}
