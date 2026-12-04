using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which accounts of the profile directory to read, for <see cref="DirectoryApi.GetAsync"/>.
/// <see cref="Local"/> is sent only when <see langword="true"/>, and every other member only when
/// it is set.
/// </summary>
public sealed record DirectoryParameters {
    /// <summary>
    /// Gets the order (<c>order</c>), or <see langword="null"/> (the default) for the server's
    /// default, the most recently active first.
    /// </summary>
    public DirectoryOrder? Order { get; init; }

    /// <summary>
    /// Gets whether to list only the server's own accounts (<c>local</c>).
    /// </summary>
    public bool Local { get; init; }

    /// <summary>
    /// Gets how many accounts to return (<c>limit</c>), or <see langword="null"/> (the default) for
    /// the server's default: 40 on Mastodon, at most 80.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Gets how many accounts to skip (<c>offset</c>), for the next page, or
    /// <see langword="null"/> (the default) for none.
    /// </summary>
    public int? Offset { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Order), Order is { } order ? QueryBuilder.WireName(order.ToString()) : null);
        query.Add(nameof(Local), Local ? true : null);
        query.Add(nameof(Limit), Limit);
        query.Add(nameof(Offset), Offset);
    }
}
