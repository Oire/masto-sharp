using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// A message in one of Pleroma's chats (<see cref="Chat"/>), not Mastodon's
/// (<see cref="Servers.ServerFeature.Chats"/>).
/// </summary>
/// <remarks>
/// <see cref="Content"/> is HTML as the server sent it: untrusted, for the caller to sanitize.
/// </remarks>
public sealed record ChatMessage {
    /// <summary>Gets the message's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the ID of the chat the message is in.</summary>
    public string ChatId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the ID of the account that sent the message.</summary>
    public string AccountId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the message's text, as HTML: untrusted, for the caller to sanitize. <see langword="null"/>
    /// for a message that is an attachment alone.
    /// </summary>
    public string? Content { get; init; }

    /// <summary>Gets when the message was sent.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets the custom emoji used in the message. Empty when there are none.</summary>
    public IReadOnlyList<CustomEmoji> Emojis { get; init => field = value ?? []; } = [];

    /// <summary>Gets the media attached to the message, or <see langword="null"/> when there is none.</summary>
    public MediaAttachment? Attachment { get; init; }

    /// <summary>
    /// Gets the preview card of the first link in the message, or <see langword="null"/> when there
    /// is none.
    /// </summary>
    public PreviewCard? Card { get; init; }

    /// <summary>Gets whether the user has not read the message yet.</summary>
    public bool Unread { get; init; }

    /// <summary>
    /// Gets the key the message was sent with (<see cref="ChatMessageParameters.IdempotencyKey"/>),
    /// which the server gives back only for a few minutes after sending, so a client can match the
    /// message it showed while sending; otherwise <see langword="null"/>.
    /// </summary>
    public string? IdempotencyKey { get; init; }
}
