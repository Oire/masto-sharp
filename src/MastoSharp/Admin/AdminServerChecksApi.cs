using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The checks the server runs on its own setup, as its dashboard shows them
/// (<c>/api/v2/admin/server_checks</c>), reached through <see cref="AdminApi.ServerChecks"/>.
/// Mastodon 5.0 (<see cref="Servers.ServerFeature.AdminServerChecks"/>).
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminRead"/>, granted to a user whose role may see
/// the dashboard; a user without the permission gets a <see cref="MastodonForbiddenException"/>.
/// The server returns only the checks the user's role may see.
/// </remarks>
public sealed class AdminServerChecksApi {
    private readonly MastodonClient client;

    internal AdminServerChecksApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the server checks (<c>GET /api/v2/admin/server_checks</c>), in the order of their keys;
    /// the server runs the quick ones while it answers. Mastodon 5.0
    /// (<see cref="Servers.ServerFeature.AdminServerChecks"/>). Needs
    /// <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The checks the user may see.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not see the dashboard.</exception>
    /// <exception cref="MastodonNotFoundException">The server is older than Mastodon 5.0.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<AdminServerCheck>> GetAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            "/api/v2/admin/server_checks", query: null, MastodonJsonContext.Default.IReadOnlyListAdminServerCheck,
            cancellationToken);
}
