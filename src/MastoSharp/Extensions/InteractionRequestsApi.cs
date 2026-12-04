using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// The interactions with the user's posts that wait for the user's approval, under GoToSocial's
/// interaction policies, not Mastodon's (<see cref="Servers.ServerFeature.InteractionPolicies"/>):
/// reading them, and accepting or rejecting each. Reached through
/// <see cref="MastodonClient.InteractionRequests"/>.
/// </summary>
/// <remarks>
/// Reading needs the <c>read:notifications</c> scope, accepting and rejecting
/// <c>write:statuses</c>.
/// </remarks>
public sealed class InteractionRequestsApi {
    private const string RequestsPath = "/api/v1/interaction_requests";

    private readonly MastodonClient client;

    internal InteractionRequestsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the interaction requests waiting for the user's approval
    /// (<c>GET /api/v1/interaction_requests</c>), newest first.
    /// </summary>
    /// <param name="parameters">Which requests, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. GoToSocial returns 40
    /// requests by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of interaction requests.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> leaves out favorites, replies and reblogs alike.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<InteractionRequest>> GetAsync(
        InteractionRequestParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query, nameof(parameters));
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            RequestsPath, query, MastodonJsonContext.Default.IReadOnlyListInteractionRequest, cancellationToken);
    }

    /// <summary>Gets one interaction request (<c>GET /api/v1/interaction_requests/:id</c>).</summary>
    /// <param name="id">The interaction request's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The interaction request.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no interaction request with that ID for the user.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<InteractionRequest> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            RequestPath(id), query: null, MastodonJsonContext.Default.InteractionRequest, cancellationToken);

    /// <summary>
    /// Accepts an interaction (<c>POST /api/v1/interaction_requests/:id/authorize</c>): the
    /// favorite, reply or reblog then counts, and its account is told.
    /// </summary>
    /// <param name="id">The interaction request's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The interaction request, with its <see cref="InteractionRequest.AcceptedAt"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no interaction request with that ID for the user.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<InteractionRequest> AcceptAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "authorize", cancellationToken);

    /// <summary>
    /// Rejects an interaction (<c>POST /api/v1/interaction_requests/:id/reject</c>): the favorite,
    /// reply or reblog is not counted.
    /// </summary>
    /// <param name="id">The interaction request's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The interaction request, with its <see cref="InteractionRequest.RejectedAt"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no interaction request with that ID for the user.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<InteractionRequest> RejectAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync(id, "reject", cancellationToken);

    private Task<InteractionRequest> PostAsync(string id, string action, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, $"{RequestPath(id)}/{action}", query: null, content: null,
            MastodonJsonContext.Default.InteractionRequest, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string RequestPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{RequestsPath}/{Uri.EscapeDataString(id)}";
    }
}
