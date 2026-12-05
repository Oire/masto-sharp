using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The accounts the server suggests the user follow, and removing one from the suggestions.
/// Reached through <see cref="MastodonClient.Suggestions"/>.
/// </summary>
public sealed class SuggestionsApi {
    private readonly MastodonClient client;

    internal SuggestionsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the accounts the server suggests the user follow, each with why
    /// (<c>GET /api/v2/suggestions</c>). Mastodon 3.4 (<see cref="ServerFeature.SuggestionsV2"/>);
    /// on a server without it, <see cref="GetLegacyAsync"/>.
    /// </summary>
    /// <param name="limit">
    /// How many suggestions to return, or <see langword="null"/> (the default) for the server's
    /// default: 40 on Mastodon, at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The suggestions; empty when the server has none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<AccountSuggestion>> GetAsync(
        int? limit = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            "/api/v2/suggestions", new QueryBuilder().Add("Limit", limit),
            MastodonJsonContext.Default.IReadOnlyListAccountSuggestion, cancellationToken);

    /// <summary>
    /// Gets the accounts the server suggests the user follow, without why
    /// (<c>GET /api/v1/suggestions</c>): the older list, deprecated since Mastodon 3.4 in favor
    /// of <see cref="GetAsync"/>, for servers that have only it
    /// (<see cref="ServerFeature.SuggestionsV2"/> unsupported).
    /// </summary>
    /// <param name="limit">
    /// How many accounts to return, or <see langword="null"/> (the default) for the server's
    /// default: 40 on Mastodon, at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The suggested accounts; empty when the server has none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Account>> GetLegacyAsync(
        int? limit = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            "/api/v1/suggestions", new QueryBuilder().Add("Limit", limit),
            MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);

    /// <summary>
    /// Removes an account from the user's suggestions, so it is not suggested again
    /// (<c>DELETE /api/v1/suggestions/:account_id</c>).
    /// </summary>
    /// <param name="accountId">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the account is removed.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task RemoveAsync(string accountId, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        return client.Http.SendAsync(
            HttpMethod.Delete, $"/api/v1/suggestions/{Uri.EscapeDataString(accountId)}", query: null,
            content: null, cancellationToken);
    }
}
