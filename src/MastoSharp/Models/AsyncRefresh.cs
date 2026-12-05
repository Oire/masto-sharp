namespace Oire.MastoSharp.Models;

/// <summary>
/// A background refresh the server started, such as the search for a thread's missing remote
/// replies that reading a status's context may start on Mastodon 4.5 and later
/// (<see cref="Servers.ServerFeature.ContextAsyncRefresh"/>). It says only when asking again could
/// be worthwhile; it never promises new data.
/// </summary>
/// <remarks>
/// <see cref="StatusContext.AsyncRefresh"/> reads it from the context's
/// <c>Mastodon-Async-Refresh</c> header, which gives <see cref="Id"/>,
/// <see cref="RetryAfter"/> and, when the server has one, <see cref="ResultCount"/>;
/// <see cref="Api.StatusesApi.GetAsyncRefreshAsync"/> reads where it stands, with
/// <see cref="Status"/> and <see cref="ResultCount"/>. Mastodon marks the API experimental.
/// </remarks>
public sealed record AsyncRefresh {
    /// <summary>Gets the refresh's ID, which <see cref="Api.StatusesApi.GetAsyncRefreshAsync"/> takes.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets where the refresh stands, or the default (a null value) when it came from the
    /// context's header, which does not say.
    /// </summary>
    public AsyncRefreshStatus Status { get; init; }

    /// <summary>
    /// Gets how many results the refresh has fetched so far, or <see langword="null"/> when the
    /// server did not say. A finished refresh with 0 found nothing new.
    /// </summary>
    public int? ResultCount { get; init; }

    /// <summary>
    /// Gets how long to wait, at least, before asking again (the header's <c>retry</c>), or
    /// <see langword="null"/> when the refresh was not read from the header.
    /// </summary>
    public TimeSpan? RetryAfter { get; init; }
}
