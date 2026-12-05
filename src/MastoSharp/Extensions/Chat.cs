using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// One of Pleroma's chats: private one-to-one messages with another account, apart from posts.
/// Not Mastodon's; Akkoma removed them in its 2022.08 release
/// (<see cref="Servers.ServerFeature.Chats"/>). Reached through <see cref="ChatsApi"/>.
/// </summary>
public sealed record Chat {
    /// <summary>Gets the chat's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the other account in the chat.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>Gets how many of the chat's messages the user has not read.</summary>
    public int Unread { get; init; }

    /// <summary>Gets the chat's latest message, or <see langword="null"/> when it has none yet.</summary>
    public ChatMessage? LastMessage { get; init; }

    /// <summary>Gets when the chat last changed (its latest message, or when it was created).</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Gets whether the user pinned the chat, or <see langword="null"/> when the server did not say
    /// (Pleroma before chats could be pinned).
    /// </summary>
    public bool? Pinned { get; init; }
}
