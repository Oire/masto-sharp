namespace Oire.MastoSharp.Extensions;

/// <summary>
/// A chat message to send, for <see cref="ChatsApi.SendAsync"/>. It needs <see cref="Content"/>,
/// <see cref="MediaId"/> or both.
/// </summary>
public sealed record ChatMessageParameters {
    /// <summary>
    /// Gets the message's text (<c>content</c>), or <see langword="null"/> for a message that is an
    /// attachment alone.
    /// </summary>
    public string? Content { get; init; }

    /// <summary>
    /// Gets the ID of an uploaded media attachment to send with the message (<c>media_id</c>), or
    /// <see langword="null"/> (the default) for none. Upload it with
    /// <see cref="Api.MediaApi"/> first.
    /// </summary>
    public string? MediaId { get; init; }

    /// <summary>
    /// Gets the key that makes sending idempotent (the <c>Idempotency-Key</c> header), or
    /// <see langword="null"/> (the default) for a new one on each call. The server gives it back on
    /// the message for a few minutes (<see cref="ChatMessage.IdempotencyKey"/>), and a caller that
    /// retries after a connection failure passes the same key each time.
    /// </summary>
    public string? IdempotencyKey { get; init; }

    internal void Validate(string parameterName) {
        if (string.IsNullOrWhiteSpace(Content) && string.IsNullOrEmpty(MediaId)) {
            throw new ArgumentException("A chat message needs text or media.", parameterName);
        }
    }

    internal ChatMessageBody ToBody() => new() {
        Content = string.IsNullOrWhiteSpace(Content) ? null : Content,
        MediaId = string.IsNullOrEmpty(MediaId) ? null : MediaId,
    };
}
