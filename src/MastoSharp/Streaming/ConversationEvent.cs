using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A private conversation has a new status (the <c>conversation</c> event), on the
/// <see cref="StreamName.Direct"/> stream.
/// </summary>
public sealed record ConversationEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="conversation">The conversation, with its latest status.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="conversation"/> is <see langword="null"/>.</exception>
    public ConversationEvent(Conversation conversation, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(conversation);
        Conversation = conversation;
    }

    /// <summary>Gets the conversation, with its latest status.</summary>
    public Conversation Conversation { get; }
}
