namespace Oire.MastoSharp.Models;

/// <summary>
/// A status's place in its thread (the documentation's <c>Context</c>): the statuses above it and
/// the replies below it, for a thread view.
/// </summary>
public sealed record StatusContext {
    /// <summary>
    /// Gets the statuses the status replies to, oldest first, up to the start of the thread.
    /// Empty when the status starts it.
    /// </summary>
    public IReadOnlyList<Status> Ancestors { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the replies to the status and their replies, in thread order (depth first). Empty
    /// when there are none.
    /// </summary>
    public IReadOnlyList<Status> Descendants { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the background search for more remote replies that reading the context started, from
    /// the response's <c>Mastodon-Async-Refresh</c> header (Mastodon 4.5,
    /// <see cref="Servers.ServerFeature.ContextAsyncRefresh"/>), or <see langword="null"/> when
    /// there is none. When there is one, reading the context again after
    /// <see cref="AsyncRefresh.RetryAfter"/> may bring more replies.
    /// </summary>
    public AsyncRefresh? AsyncRefresh { get; init; }
}
