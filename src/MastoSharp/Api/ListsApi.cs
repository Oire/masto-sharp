using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Lists: the user's own groups of followed accounts (custom feeds, in Mastodon 5.0's interface),
/// each with a timeline of its members' posts (<see cref="TimelinesApi.GetListAsync"/>), and the
/// members themselves. Reached through <see cref="MastodonClient.Lists"/>.
/// </summary>
public sealed class ListsApi {
    private const string ListsPath = "/api/v1/lists";

    private readonly MastodonClient client;

    internal ListsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets all of the user's lists (<c>GET /api/v1/lists</c>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The lists; empty when the user has none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<MastodonList>> GetAllAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            ListsPath, query: null, MastodonJsonContext.Default.IReadOnlyListMastodonList, cancellationToken);

    /// <summary>
    /// Gets one of the user's lists (<c>GET /api/v1/lists/:id</c>).
    /// </summary>
    /// <param name="id">The list's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The list.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no list with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<MastodonList> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(ListPath(id), query: null, MastodonJsonContext.Default.MastodonList, cancellationToken);

    /// <summary>
    /// Creates a list (<c>POST /api/v1/lists</c>).
    /// </summary>
    /// <param name="parameters">
    /// The list's title and settings; a setting left <see langword="null"/> gets the server's
    /// default.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new list.</returns>
    /// <exception cref="ArgumentException">The title is empty or white space.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the list, such as a user who has reached the server's limit of lists.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<MastodonList> CreateAsync(ListParameters parameters, CancellationToken cancellationToken = default) {
        ValidateParameters(parameters);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, ListsPath, parameters.ToBody(), InternalJsonContext.Default.ListBody,
            MastodonJsonContext.Default.MastodonList, cancellationToken);
    }

    /// <summary>
    /// Changes a list's title and settings (<c>PUT /api/v1/lists/:id</c>).
    /// </summary>
    /// <param name="id">The list's ID.</param>
    /// <param name="parameters">
    /// The list's title, which is always sent, and its settings; a setting left
    /// <see langword="null"/> stays as it is.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed list.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty, or the title is empty or white space.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no list with that ID.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<MastodonList> UpdateAsync(
        string id, ListParameters parameters, CancellationToken cancellationToken = default) {
        var path = ListPath(id);
        ValidateParameters(parameters);

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, parameters.ToBody(), InternalJsonContext.Default.ListBody,
            MastodonJsonContext.Default.MastodonList, cancellationToken);
    }

    /// <summary>
    /// Deletes a list (<c>DELETE /api/v1/lists/:id</c>). The accounts on it are not unfollowed.
    /// </summary>
    /// <param name="id">The list's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the list is deleted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no list with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, ListPath(id), query: null, content: null, cancellationToken);

    /// <summary>
    /// Gets a page of the accounts on a list (<c>GET /api/v1/lists/:id/accounts</c>).
    /// </summary>
    /// <remarks>
    /// The pages go by IDs of the server's own, not the accounts' IDs: take the next page from
    /// <see cref="Page{T}.Next"/>. A <see cref="Paging.Limit"/> of 0 returns every member at once,
    /// on a single page, as Mastodon allows.
    /// </remarks>
    /// <param name="id">The list's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the first. Mastodon returns 40
    /// accounts by default, and at most 80; a limit of 0 returns them all.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no list with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetAccountsAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) {
        var path = ListPath(id) + "/accounts";
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            path, query, MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);
    }

    /// <summary>
    /// Adds accounts to a list (<c>POST /api/v1/lists/:id/accounts</c>). Mastodon adds only
    /// accounts the user follows, or has asked to follow.
    /// </summary>
    /// <param name="id">The list's ID.</param>
    /// <param name="accountIds">
    /// The IDs of the accounts to add; when there is none, nothing is sent.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the accounts are added.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or one of <paramref name="accountIds"/> is null or empty.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">
    /// The user has no list with that ID, or one of the accounts does not exist.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// One of the accounts is on the list already, or the user does not follow it.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task AddAccountsAsync(
        string id, IReadOnlyList<string> accountIds, CancellationToken cancellationToken = default) =>
        SendAccountsAsync(HttpMethod.Post, id, accountIds, cancellationToken);

    /// <summary>
    /// Removes accounts from a list (<c>DELETE /api/v1/lists/:id/accounts</c>). The user still
    /// follows them.
    /// </summary>
    /// <param name="id">The list's ID.</param>
    /// <param name="accountIds">
    /// The IDs of the accounts to remove; when there is none, nothing is sent.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the accounts are removed.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or one of <paramref name="accountIds"/> is null or empty.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no list with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task RemoveAccountsAsync(
        string id, IReadOnlyList<string> accountIds, CancellationToken cancellationToken = default) =>
        SendAccountsAsync(HttpMethod.Delete, id, accountIds, cancellationToken);

    private Task SendAccountsAsync(
        HttpMethod method, string id, IReadOnlyList<string> accountIds, CancellationToken cancellationToken) {
        var path = ListPath(id) + "/accounts";
        ArgumentNullException.ThrowIfNull(accountIds);

        if (accountIds.Any(string.IsNullOrEmpty)) {
            throw new ArgumentException("An account ID is null or empty.", nameof(accountIds));
        }

        if (accountIds.Count == 0) {
            return Task.CompletedTask;
        }

        var content = MastodonHttp.CreateJsonContent(
            new ListAccountsBody { AccountIds = accountIds }, InternalJsonContext.Default.ListAccountsBody);

        return client.Http.SendAsync(method, path, query: null, content, cancellationToken);
    }

    private static void ValidateParameters(ListParameters parameters) {
        ArgumentNullException.ThrowIfNull(parameters);

        if (string.IsNullOrWhiteSpace(parameters.Title)) {
            throw new ArgumentException("A list needs a title.", nameof(parameters));
        }
    }

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string ListPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{ListsPath}/{Uri.EscapeDataString(id)}";
    }
}
