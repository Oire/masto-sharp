using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// One of Pleroma's chats changed, usually because a message arrived, which is the chat's
/// <see cref="Chat.LastMessage"/> (the <c>pleroma:chat_update</c> event, on the
/// <see cref="StreamName.UserPleromaChat"/> stream and the user's own). Not Mastodon's
/// (<see cref="Servers.ServerFeature.Chats"/>).
/// </summary>
public sealed record ChatUpdateEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="chat">The chat as it is now.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="chat"/> is <see langword="null"/>.</exception>
    public ChatUpdateEvent(Chat chat, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(chat);
        Chat = chat;
    }

    /// <summary>Gets the chat as it is now, with the message that arrived as its latest.</summary>
    public Chat Chat { get; }
}
