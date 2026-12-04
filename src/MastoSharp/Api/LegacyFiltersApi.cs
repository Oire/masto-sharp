using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Filters v1 (<c>/api/v1/filters</c>): one word or phrase per filter. Reached through
/// <see cref="MastodonClient.LegacyFilters"/>. For servers without filters v2
/// (<see cref="ServerFeature.FiltersV2"/> unsupported: Mastodon before 4.0, and the other servers
/// the feature table names); where <see cref="ServerFeature.FiltersV1"/> is unsupported, the server
/// has only <see cref="MastodonClient.Filters"/>.
/// </summary>
/// <remarks>
/// <para>
/// The server only stores a v1 filter, and the client applies it: it hides or collapses the
/// statuses whose text matches the phrase in the places the filter names. The exception is an
/// <see cref="LegacyFilter.Irreversible"/> filter, which the server applies itself in the home
/// timeline and the notifications.
/// </para>
/// <para>
/// On a server with filters v2, these endpoints show only the keywords of the v2 filters, each as
/// a v1 filter of its own; the statuses a v2 filter matches are not shown. Prefer
/// <see cref="MastodonClient.Filters"/> there.
/// </para>
/// </remarks>
public sealed class LegacyFiltersApi {
    private const string FiltersPath = "/api/v1/filters";

    private readonly MastodonClient client;

    internal LegacyFiltersApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets all of the user's v1 filters (<c>GET /api/v1/filters</c>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filters; empty when the user has none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<LegacyFilter>> GetAllAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            FiltersPath, query: null, MastodonJsonContext.Default.IReadOnlyListLegacyFilter, cancellationToken);

    /// <summary>
    /// Gets one of the user's v1 filters (<c>GET /api/v1/filters/:id</c>).
    /// </summary>
    /// <param name="id">The filter's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filter.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<LegacyFilter> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(FilterPath(id), query: null, MastodonJsonContext.Default.LegacyFilter, cancellationToken);

    /// <summary>
    /// Creates a v1 filter (<c>POST /api/v1/filters</c>).
    /// </summary>
    /// <param name="parameters">
    /// The filter's phrase, contexts and settings; a setting left <see langword="null"/> gets the
    /// server's default.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new filter.</returns>
    /// <exception cref="ArgumentException">
    /// The phrase is empty or white space, there is no context or one without a value, or the
    /// expiry is shorter than one second.
    /// </exception>
    /// <exception cref="MastodonValidationException">The server refused the filter.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<LegacyFilter> CreateAsync(
        LegacyFilterParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(nameof(parameters));

        return client.Http.SendJsonAsync(
            HttpMethod.Post, FiltersPath, parameters.ToBody(), InternalJsonContext.Default.LegacyFilterBody,
            MastodonJsonContext.Default.LegacyFilter, cancellationToken);
    }

    /// <summary>
    /// Changes a v1 filter (<c>PUT /api/v1/filters/:id</c>).
    /// </summary>
    /// <param name="id">The filter's ID.</param>
    /// <param name="parameters">
    /// The filter's phrase and contexts, which are always sent, and its settings; a setting left
    /// <see langword="null"/> stays as it is.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed filter.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, the phrase is empty or white space, there is no context or
    /// one without a value, or the expiry is shorter than one second.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the change, such as Mastodon refusing to change, through v1, the
    /// settings of a v2 filter with more than one keyword.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<LegacyFilter> UpdateAsync(
        string id, LegacyFilterParameters parameters, CancellationToken cancellationToken = default) {
        var path = FilterPath(id);
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(nameof(parameters));

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, parameters.ToBody(), InternalJsonContext.Default.LegacyFilterBody,
            MastodonJsonContext.Default.LegacyFilter, cancellationToken);
    }

    /// <summary>
    /// Deletes a v1 filter (<c>DELETE /api/v1/filters/:id</c>).
    /// </summary>
    /// <param name="id">The filter's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the filter is deleted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, FilterPath(id), query: null, content: null, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string FilterPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{FiltersPath}/{Uri.EscapeDataString(id)}";
    }
}
