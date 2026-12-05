using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// Pleroma's chats: private one-to-one messages with another account, apart from posts, an
/// extension of Pleroma, not Mastodon's; Akkoma removed them in its 2022.08 release
/// (<see cref="Servers.ServerFeature.Chats"/>). Reached through <see cref="MastodonClient.Chats"/>.
/// </summary>
/// <remarks>
/// A new message arrives on the streaming API as a <see cref="ChatUpdateEvent"/>, and as a
/// notification of the type <see cref="Models.NotificationType.PleromaChatMention"/>, which Pleroma
/// sends only when the notifications are asked for it by type. Reading needs the
/// <c>read:chats</c> scope, everything else <c>write:chats</c>.
/// </remarks>
public sealed class ChatsApi {
    private const string ChatsPath = "/api/v1/pleroma/chats";
    private const string IdempotencyKeyHeader = "Idempotency-Key";

    private readonly MastodonClient client;

    internal ChatsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the user's chats (<c>GET /api/v2/pleroma/chats</c>), the one changed last
    /// first.
    /// </summary>
    /// <param name="withMuted">
    /// Whether to include the chats with accounts the user muted (<c>with_muted</c>, sent only when
    /// <see langword="true"/>); by default they are left out.
    /// </param>
    /// <param name="pinnedOnly">
    /// Whether to read only the chats the user pinned (<c>pinned</c>, sent only when
    /// <see langword="true"/>).
    /// </param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of chats.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Chat>> GetAsync(
        bool withMuted = false, bool pinnedOnly = false, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder()
            .Add(nameof(withMuted), withMuted ? true : null)
            .Add("Pinned", pinnedOnly ? true : null);
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            "/api/v2/pleroma/chats", query, MastodonJsonContext.Default.IReadOnlyListChat, cancellationToken);
    }

    /// <summary>
    /// Gets the user's chat with an account, starting one when there is none
    /// (<c>POST /api/v1/pleroma/chats/by-account-id/:id</c>).
    /// </summary>
    /// <param name="accountId">The other account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chat.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no account with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Chat> GetOrCreateAsync(string accountId, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        return client.Http.SendAsync(
            HttpMethod.Post, $"{ChatsPath}/by-account-id/{Uri.EscapeDataString(accountId)}", query: null,
            content: null, MastodonJsonContext.Default.Chat, cancellationToken);
    }

    /// <summary>Gets one of the user's chats (<c>GET /api/v1/pleroma/chats/:id</c>).</summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chat.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no chat with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Chat> GetByIdAsync(string chatId, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(ChatPath(chatId), query: null, MastodonJsonContext.Default.Chat, cancellationToken);

    /// <summary>
    /// Gets a page of a chat's messages (<c>GET /api/v1/pleroma/chats/:id/messages</c>), newest
    /// first.
    /// </summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of messages.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no chat with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<ChatMessage>> GetMessagesAsync(
        string chatId, Paging? paging = null, CancellationToken cancellationToken = default) {
        var path = ChatPath(chatId) + "/messages";
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            path, query, MastodonJsonContext.Default.IReadOnlyListChatMessage, cancellationToken);
    }

    /// <summary>Sends a message in a chat (<c>POST /api/v1/pleroma/chats/:id/messages</c>).</summary>
    /// <remarks>
    /// Sending is idempotent by <see cref="ChatMessageParameters.IdempotencyKey"/>, sent as the
    /// <c>Idempotency-Key</c> header: without one, each call sends a new key.
    /// </remarks>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="parameters">The message.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The message sent.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="chatId"/> is empty, or <paramref name="parameters"/> has neither text nor media.
    /// </exception>
    /// <exception cref="MastodonValidationException">The server refused the message, with the details.</exception>
    /// <exception cref="MastodonBadRequestException">The other account no longer exists, or refuses chat messages.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<ChatMessage> SendAsync(
        string chatId, ChatMessageParameters parameters, CancellationToken cancellationToken = default) {
        var path = ChatPath(chatId) + "/messages";
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(nameof(parameters));

        var headers = new Dictionary<string, string>(StringComparer.Ordinal) {
            [IdempotencyKeyHeader] = string.IsNullOrEmpty(parameters.IdempotencyKey)
                ? Guid.NewGuid().ToString("N")
                : parameters.IdempotencyKey,
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, path, parameters.ToBody(), InternalJsonContext.Default.ChatMessageBody,
            MastodonJsonContext.Default.ChatMessage, cancellationToken, headers);
    }

    /// <summary>
    /// Deletes a message from a chat (<c>DELETE /api/v1/pleroma/chats/:id/messages/:message_id</c>):
    /// one of the user's own is deleted for both accounts, one of the other account's only from
    /// the user's view of the chat.
    /// </summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="messageId">The message's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The deleted message.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> or <paramref name="messageId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no such chat or message.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<ChatMessage> DeleteMessageAsync(
        string chatId, string messageId, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, MessagePath(chatId, messageId), query: null, content: null,
            MastodonJsonContext.Default.ChatMessage, cancellationToken);

    /// <summary>
    /// Marks a chat's messages as read, up to and including one (<c>POST /api/v1/pleroma/chats/:id/read</c>).
    /// </summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="lastReadId">
    /// The ID of the last message read, usually the chat's <see cref="Chat.LastMessage"/>; Pleroma
    /// requires it, so that a message that arrived meanwhile stays unread.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chat, with its <see cref="Chat.Unread"/> count as it is now.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> or <paramref name="lastReadId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no chat with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Chat> MarkReadAsync(string chatId, string lastReadId, CancellationToken cancellationToken = default) {
        var path = ChatPath(chatId) + "/read";
        ArgumentException.ThrowIfNullOrEmpty(lastReadId);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, path, new ChatReadBody { LastReadId = lastReadId },
            InternalJsonContext.Default.ChatReadBody, MastodonJsonContext.Default.Chat, cancellationToken);
    }

    /// <summary>
    /// Marks one message of a chat as read
    /// (<c>POST /api/v1/pleroma/chats/:id/messages/:message_id/read</c>).
    /// </summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="messageId">The message's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The message, now read.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> or <paramref name="messageId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no such chat or message.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<ChatMessage> MarkMessageReadAsync(
        string chatId, string messageId, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, MessagePath(chatId, messageId) + "/read", query: null, content: null,
            MastodonJsonContext.Default.ChatMessage, cancellationToken);

    /// <summary>
    /// Pins a chat, so it can be listed apart (<c>POST /api/v1/pleroma/chats/:id/pin</c>), on a
    /// Pleroma version that can pin chats.
    /// </summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chat, now pinned.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no chat with that ID, or the server cannot pin chats.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Chat> PinAsync(string chatId, CancellationToken cancellationToken = default) =>
        PostAsync(chatId, "pin", cancellationToken);

    /// <summary>
    /// Unpins a chat (<c>POST /api/v1/pleroma/chats/:id/unpin</c>), on a Pleroma version that can
    /// pin chats.
    /// </summary>
    /// <param name="chatId">The chat's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chat, no longer pinned.</returns>
    /// <exception cref="ArgumentException"><paramref name="chatId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no chat with that ID, or the server cannot pin chats.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Chat> UnpinAsync(string chatId, CancellationToken cancellationToken = default) =>
        PostAsync(chatId, "unpin", cancellationToken);

    private Task<Chat> PostAsync(string chatId, string action, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, $"{ChatPath(chatId)}/{action}", query: null, content: null,
            MastodonJsonContext.Default.Chat, cancellationToken);

    // Every method's chat parameter is named chatId, so the exception names the caller's parameter.
    private static string ChatPath(string chatId) {
        ArgumentException.ThrowIfNullOrEmpty(chatId);

        return $"{ChatsPath}/{Uri.EscapeDataString(chatId)}";
    }

    private static string MessagePath(string chatId, string messageId) {
        var chatPath = ChatPath(chatId);
        ArgumentException.ThrowIfNullOrEmpty(messageId);

        return $"{chatPath}/messages/{Uri.EscapeDataString(messageId)}";
    }
}
