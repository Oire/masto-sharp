using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Searching the server for accounts, statuses and hashtags at once. Reached through
/// <see cref="MastodonClient.Search"/>. Searching for accounts alone, with an account's own
/// options, is <see cref="AccountsApi.SearchAsync"/>.
/// </summary>
public sealed class SearchApi {
    private readonly MastodonClient client;

    internal SearchApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Searches for accounts, statuses and hashtags (<c>GET /api/v2/search</c>). The pages go by
    /// <see cref="SearchParameters.Offset"/>, not by the <c>Link</c> header.
    /// </summary>
    /// <param name="query">
    /// What to search for (<c>q</c>): words, a handle, a hashtag, or an address to resolve. On
    /// Mastodon, a status search also reads operators such as <c>from:alice</c>.
    /// </param>
    /// <param name="parameters">How to search, or <see langword="null"/> (the default) for the server's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The results, by kind; a kind not asked for, or with nothing found, is empty. Without a
    /// token, or where the server has no full-text search, Mastodon finds statuses only by their
    /// address.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="query"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="query"/> is empty or white space, which Mastodon 5.0 answers with a 400.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">
    /// <see cref="SearchParameters.Resolve"/> or <see cref="SearchParameters.Offset"/> was sent
    /// without a token, or the token is no longer valid.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<SearchResults> SearchAsync(
        string query, SearchParameters? parameters = null, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var builder = new QueryBuilder().Add("Q", query);
        parameters?.AddTo(builder);

        return client.Http.GetAsync(
            "/api/v2/search", builder, MastodonJsonContext.Default.SearchResults, cancellationToken);
    }
}
