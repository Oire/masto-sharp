namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of <c>GET /api/v1_alpha/async_refreshes/:id</c> (<c>{"async_refresh": …}</c>), which
/// the client unwraps.
/// </summary>
internal sealed record WrappedAsyncRefresh {
    /// <summary>Gets the refresh.</summary>
    public AsyncRefresh? AsyncRefresh { get; init; }
}
