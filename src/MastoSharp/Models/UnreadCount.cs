namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of the unread-count endpoints (<c>{"count": 42}</c>), which the client unwraps into
/// the number alone.
/// </summary>
internal sealed record UnreadCount {
    /// <summary>Gets the number of unread notifications (or groups), up to the request's limit.</summary>
    public int Count { get; init; }
}
