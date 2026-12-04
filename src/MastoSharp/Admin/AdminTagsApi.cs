using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The server's hashtags as its moderators manage them (<c>/api/v1/admin/tags</c>), reached
/// through <see cref="AdminApi.Tags"/>: whether each may trend, link and be listed, and how it is
/// displayed. Mastodon 4.2 (<see cref="Servers.ServerFeature.AdminTags"/>).
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminRead"/>, and changing needs
/// <see cref="Auth.OAuthScopes.AdminWrite"/>, granted to a user whose role may manage taxonomies;
/// a user without the permission gets a <see cref="MastodonForbiddenException"/>.
/// </remarks>
public sealed class AdminTagsApi {
    private const string TagsPath = "/api/v1/admin/tags";

    private readonly MastodonClient client;

    internal AdminTagsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the server's hashtags (<c>GET /api/v1/admin/tags</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the first. Mastodon returns 100
    /// hashtags by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of hashtags.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminTag>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            TagsPath, query, MastodonJsonContext.Default.IReadOnlyListAdminTag, cancellationToken);
    }

    /// <summary>
    /// Gets one hashtag (<c>GET /api/v1/admin/tags/:id</c>). Needs
    /// <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="id">The hashtag's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such hashtag.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTag> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(TagPath(id), query: null, MastodonJsonContext.Default.AdminTag, cancellationToken);

    /// <summary>
    /// Changes a hashtag (<c>PUT /api/v1/admin/tags/:id</c>), which also marks it reviewed. Needs
    /// <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The hashtag's ID.</param>
    /// <param name="parameters">What to change; what is left <see langword="null"/> stays.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag as it now is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such hashtag.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the change, as when the display name is not the hashtag's name.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTag> UpdateAsync(
        string id, AdminTagParameters parameters, CancellationToken cancellationToken = default) {
        var path = TagPath(id);
        ArgumentNullException.ThrowIfNull(parameters);

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, parameters.ToBody(), InternalJsonContext.Default.AdminTagBody,
            MastodonJsonContext.Default.AdminTag, cancellationToken);
    }

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string TagPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{TagsPath}/{Uri.EscapeDataString(id)}";
    }
}
