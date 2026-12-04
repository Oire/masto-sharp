using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Conversations: the user's private mentions (direct messages), grouped by the accounts taking
/// part, each with its latest status. Mastodon 2.6 (<see cref="Servers.ServerFeature.Conversations"/>).
/// Reached through <see cref="MastodonClient.Conversations"/>.
/// </summary>
public sealed class ConversationsApi {
    private const string ConversationsPath = "/api/v1/conversations";

    private readonly MastodonClient client;

    internal ConversationsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the user's conversations (<c>GET /api/v1/conversations</c>), the one with the
    /// newest status first.
    /// </summary>
    /// <remarks>
    /// On Mastodon the pages go by the IDs of the conversations' latest statuses, not by the
    /// conversations' own IDs: take the next page from <see cref="Page{T}.Next"/>, and fill a gap
    /// from <see cref="Page{T}.Previous"/>, rather than building a <see cref="Paging"/> from a
    /// conversation's <see cref="Conversation.Id"/>.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 20
    /// conversations by default, and at most 40.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of conversations.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Conversation>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            ConversationsPath, query, MastodonJsonContext.Default.IReadOnlyListConversation, cancellationToken);
    }

    /// <summary>
    /// Removes a conversation from the user's list (<c>DELETE /api/v1/conversations/:id</c>). Its
    /// statuses stay; a new status in it brings the conversation back.
    /// </summary>
    /// <param name="id">The conversation's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the conversation is removed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no conversation with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, ConversationPath(id), query: null, content: null, cancellationToken);

    /// <summary>
    /// Marks a conversation as read (<c>POST /api/v1/conversations/:id/read</c>).
    /// </summary>
    /// <param name="id">The conversation's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The conversation, with <see cref="Conversation.Unread"/> now <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no conversation with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Conversation> MarkReadAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, ConversationPath(id) + "/read", query: null, content: null,
            MastodonJsonContext.Default.Conversation, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string ConversationPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{ConversationsPath}/{Uri.EscapeDataString(id)}";
    }
}
