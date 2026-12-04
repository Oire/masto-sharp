using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Follow requests: the accounts asking to follow the user, when the user approves followers
/// (<see cref="Account.Locked"/>), and accepting or rejecting each. Reached through
/// <see cref="MastodonClient.FollowRequests"/>.
/// </summary>
public sealed class FollowRequestsApi {
    private const string FollowRequestsPath = "/api/v1/follow_requests";

    private readonly MastodonClient client;

    internal FollowRequestsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the accounts waiting for the user to accept their follow request
    /// (<c>GET /api/v1/follow_requests</c>).
    /// </summary>
    /// <remarks>
    /// The pages go by IDs of the server's own, not the accounts' IDs: take the next page from
    /// <see cref="Page{T}.Next"/>.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts; empty when no request is waiting.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            FollowRequestsPath, query, MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);
    }

    /// <summary>
    /// Accepts an account's follow request (<c>POST /api/v1/follow_requests/:account_id/authorize</c>),
    /// so it follows the user.
    /// </summary>
    /// <param name="accountId">The ID of the account that asked.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship, with <see cref="Relationship.FollowedBy"/> set.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">No follow request from that account is waiting.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> AuthorizeAsync(string accountId, CancellationToken cancellationToken = default) =>
        PostAsync(accountId, "authorize", cancellationToken);

    /// <summary>
    /// Rejects an account's follow request (<c>POST /api/v1/follow_requests/:account_id/reject</c>).
    /// </summary>
    /// <param name="accountId">The ID of the account that asked.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship, which the rejection leaves without a follow.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">No follow request from that account is waiting.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> RejectAsync(string accountId, CancellationToken cancellationToken = default) =>
        PostAsync(accountId, "reject", cancellationToken);

    // Both methods' parameter is named accountId, so the exception names the caller's parameter.
    private Task<Relationship> PostAsync(string accountId, string action, CancellationToken cancellationToken) {
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        return client.Http.SendAsync(
            HttpMethod.Post, $"{FollowRequestsPath}/{Uri.EscapeDataString(accountId)}/{action}", query: null,
            content: null, MastodonJsonContext.Default.Relationship, cancellationToken);
    }
}
