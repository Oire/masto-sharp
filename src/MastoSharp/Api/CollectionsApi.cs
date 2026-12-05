using System.Net;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Collections: named groups of accounts a user recommends others follow, shown on the user's
/// profile. Creating, reading, changing and deleting them, adding and removing their accounts,
/// and an account withdrawing from another user's collection. Mastodon 4.6, API version 10
/// (<see cref="ServerFeature.Collections"/>). Reached through <see cref="MastodonClient.Collections"/>.
/// </summary>
/// <remarks>
/// An account can be added only when it allows being featured
/// (<see cref="Account.FeatureApproval"/>); on Mastodon that follows the account's
/// <c>discoverable</c> setting, and an account on a server without collections cannot be added.
/// Mastodon wraps each answer in an object (<c>{"collection": …}</c>, <c>{"collections": […]}</c>,
/// <c>{"collection_item": …}</c>); these methods return what is inside. A
/// <see cref="NotificationType.AddedToCollection"/> or <see cref="NotificationType.CollectionUpdate"/>
/// notification carries its collection in <see cref="Notification.Collection"/>.
/// </remarks>
public sealed class CollectionsApi {
    private const string CollectionsPath = "/api/v1/collections";
    private const string AccountsPath = "/api/v1/accounts";

    private readonly MastodonClient client;

    internal CollectionsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Creates a collection (<c>POST /api/v1/collections</c>), with the accounts it features from
    /// the start, if any.
    /// </summary>
    /// <param name="parameters">
    /// The collection's name, settings and first accounts. <see cref="CollectionParameters.Sensitive"/>
    /// and <see cref="CollectionParameters.Discoverable"/> are required, so the caller chooses the
    /// collection's visibility (Mastodon 5.0 answers 422 without them); any other setting left
    /// <see langword="null"/> gets the server's default.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// The name is null, empty or white space, <see cref="CollectionParameters.Sensitive"/> or
    /// <see cref="CollectionParameters.Discoverable"/> is null, or one of the account IDs is null or
    /// empty. Nothing is sent.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">One of the accounts does not allow being featured.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the collection: a name or description over its limits, too many
    /// accounts, or a user who has as many collections as the server allows.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<Collection> CreateAsync(
        CollectionParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(isNew: true, nameof(parameters));

        var wrapped = await client.Http
            .SendJsonAsync(
                HttpMethod.Post, CollectionsPath, parameters.ToBody(), InternalJsonContext.Default.CollectionBody,
                InternalJsonContext.Default.WrappedCollection, cancellationToken)
            .ConfigureAwait(false);

        return Unwrap(wrapped.Collection, "POST /api/v1/collections", "collection");
    }

    /// <summary>
    /// Gets a collection with the accounts it features (<c>GET /api/v1/collections/:id</c>). It
    /// needs no token: an anonymous client reads any collection the server shows.
    /// </summary>
    /// <param name="id">The collection's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The collection and its accounts. Its owner sees the pending items too; everyone else sees
    /// only the accepted ones.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">
    /// The collection's owner blocks the user, or is suspended.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no collection with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<CollectionWithAccounts> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            CollectionPath(id), query: null, MastodonJsonContext.Default.CollectionWithAccounts, cancellationToken);

    /// <summary>
    /// Gets an account's collections, newest first
    /// (<c>GET /api/v1/accounts/:account_id/collections</c>): the discoverable ones, or all of
    /// them when the account is the user's own. It needs no token.
    /// </summary>
    /// <param name="accountId">The account's ID.</param>
    /// <param name="limit">
    /// How many collections to return, or <see langword="null"/> (the default) for the server's
    /// default: 40 on Mastodon.
    /// </param>
    /// <param name="offset">
    /// How many collections to skip, for the next page, or <see langword="null"/> (the default) for
    /// none.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The collections; empty when the account has none the user may see.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no account with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Collection>> GetForAccountAsync(
        string accountId, int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        GetListAsync(AccountPath(accountId) + "/collections", limit, offset, cancellationToken);

    /// <summary>
    /// Gets the collections an account is featured in
    /// (<c>GET /api/v1/accounts/:account_id/in_collections</c>).
    /// </summary>
    /// <param name="accountId">The account's ID; the user's own, to see where the user is featured.</param>
    /// <param name="limit">
    /// How many collections to return, or <see langword="null"/> (the default) for the server's
    /// default: 40 on Mastodon.
    /// </param>
    /// <param name="offset">
    /// How many collections to skip, for the next page, or <see langword="null"/> (the default) for
    /// none.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The collections; empty when the account is featured in none.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The server does not show the user that account's collections.</exception>
    /// <exception cref="MastodonNotFoundException">There is no account with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Collection>> GetContainingAsync(
        string accountId, int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        GetListAsync(AccountPath(accountId) + "/in_collections", limit, offset, cancellationToken);

    /// <summary>
    /// Changes a collection's name and settings (<c>PATCH /api/v1/collections/:id</c>). Its
    /// accounts change through <see cref="AddAccountAsync"/> and <see cref="RemoveItemAsync"/>.
    /// The accounts it features get a <see cref="NotificationType.CollectionUpdate"/> notification.
    /// </summary>
    /// <param name="id">The collection's ID.</param>
    /// <param name="parameters">
    /// What to change; a member left <see langword="null"/> stays as it is, and
    /// <see cref="CollectionParameters.AccountIds"/> must be left <see langword="null"/>.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or <paramref name="parameters"/> change nothing, set an
    /// empty or white-space name, or name accounts.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The collection is another user's.</exception>
    /// <exception cref="MastodonNotFoundException">There is no collection with that ID.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<Collection> UpdateAsync(
        string id, CollectionParameters parameters, CancellationToken cancellationToken = default) {
        var path = CollectionPath(id);
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(isNew: false, nameof(parameters));

        var wrapped = await client.Http
            .SendJsonAsync(
                HttpMethod.Patch, path, parameters.ToBody(), InternalJsonContext.Default.CollectionBody,
                InternalJsonContext.Default.WrappedCollection, cancellationToken)
            .ConfigureAwait(false);

        return Unwrap(wrapped.Collection, "PATCH /api/v1/collections/:id", "collection");
    }

    /// <summary>
    /// Deletes one of the user's collections (<c>DELETE /api/v1/collections/:id</c>).
    /// </summary>
    /// <param name="id">The collection's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the collection is deleted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The collection is another user's.</exception>
    /// <exception cref="MastodonNotFoundException">There is no collection with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, CollectionPath(id), query: null, content: null, cancellationToken);

    /// <summary>
    /// Adds an account to one of the user's collections
    /// (<c>POST /api/v1/collections/:collection_id/items</c>). A local account is
    /// <see cref="CollectionItemState.Accepted"/> at once and gets a
    /// <see cref="NotificationType.AddedToCollection"/> notification; an account on another
    /// server stays <see cref="CollectionItemState.Pending"/> until its server answers.
    /// </summary>
    /// <param name="collectionId">The collection's ID.</param>
    /// <param name="accountId">
    /// The ID of the account to add, which must allow being featured
    /// (<see cref="Account.FeatureApproval"/>).
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new item, whose <see cref="CollectionItem.Id"/> <see cref="RemoveItemAsync"/> takes.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="collectionId"/> or <paramref name="accountId"/> is empty.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">
    /// The collection is another user's, or the account does not allow being featured. Mastodon
    /// also answers 403 for a local account that is not discoverable
    /// (<see cref="Account.Discoverable"/>).
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no collection or account with that ID.</exception>
    /// <exception cref="MastodonValidationException">
    /// The account could not be added, such as to a collection that is full.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<CollectionItem> AddAccountAsync(
        string collectionId, string accountId, CancellationToken cancellationToken = default) {
        var path = CollectionPath(collectionId, nameof(collectionId)) + "/items";
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        var wrapped = await client.Http
            .SendJsonAsync(
                HttpMethod.Post, path, new CollectionItemBody { AccountId = accountId },
                InternalJsonContext.Default.CollectionItemBody, InternalJsonContext.Default.WrappedCollectionItem,
                cancellationToken)
            .ConfigureAwait(false);

        return Unwrap(wrapped.CollectionItem, "POST /api/v1/collections/:collection_id/items", "collection_item");
    }

    /// <summary>
    /// Removes an account from one of the user's collections
    /// (<c>DELETE /api/v1/collections/:collection_id/items/:id</c>).
    /// </summary>
    /// <param name="collectionId">The collection's ID.</param>
    /// <param name="itemId">The item's ID (<see cref="CollectionItem.Id"/>), not the account's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the account is removed.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="collectionId"/> or <paramref name="itemId"/> is empty.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The collection is another user's.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such collection, or no such item in it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task RemoveItemAsync(string collectionId, string itemId, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, ItemPath(collectionId, itemId), query: null, content: null, cancellationToken);

    /// <summary>
    /// Takes the user out of another user's collection, withdrawing the user's consent to be
    /// featured in it (<c>POST /api/v1/collections/:collection_id/items/:id/revoke</c>). The item
    /// becomes <see cref="CollectionItemState.Revoked"/>.
    /// </summary>
    /// <param name="collectionId">The collection's ID.</param>
    /// <param name="itemId">
    /// The ID of the item that features the user (<see cref="CollectionItem.Id"/>), not the
    /// user's account ID.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the user is out of the collection.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="collectionId"/> or <paramref name="itemId"/> is empty.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The item does not feature the user.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such collection, or no such item in it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task RevokeAsync(string collectionId, string itemId, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, ItemPath(collectionId, itemId) + "/revoke", query: null, content: null,
            cancellationToken);

    private async Task<IReadOnlyList<Collection>> GetListAsync(
        string path, int? limit, int? offset, CancellationToken cancellationToken) {
        var query = new QueryBuilder().Add("Limit", limit).Add("Offset", offset);

        var wrapped = await client.Http
            .GetAsync(path, query, InternalJsonContext.Default.WrappedCollections, cancellationToken)
            .ConfigureAwait(false);

        return wrapped.Collections;
    }

    private static T Unwrap<T>(T? value, string endpoint, string member)
        where T : class =>
        value ?? throw new MastodonResponseException(
            $"The response to {endpoint} has no {member}.", HttpStatusCode.OK, string.Empty, innerException: null);

    private static string CollectionPath(string id, string paramName = "id") {
        ArgumentException.ThrowIfNullOrEmpty(id, paramName);

        return $"{CollectionsPath}/{Uri.EscapeDataString(id)}";
    }

    private static string ItemPath(string collectionId, string itemId) {
        var path = CollectionPath(collectionId, nameof(collectionId));
        ArgumentException.ThrowIfNullOrEmpty(itemId);

        return $"{path}/items/{Uri.EscapeDataString(itemId)}";
    }

    private static string AccountPath(string accountId) {
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        return $"{AccountsPath}/{Uri.EscapeDataString(accountId)}";
    }
}
