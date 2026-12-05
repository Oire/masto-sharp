using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// How to search for accounts, for <see cref="AccountsApi.SearchAsync"/>. Each flag is sent only
/// when <see langword="true"/>, and a number only when it is set.
/// </summary>
public sealed record AccountSearchParameters {
    /// <summary>
    /// Gets whether to look the query up through WebFinger when it is a full address
    /// (<c>alice@example.org</c>) of an account the server does not know yet (<c>resolve</c>).
    /// Needs a token.
    /// </summary>
    public bool Resolve { get; init; }

    /// <summary>
    /// Gets whether to find only accounts the user follows (<c>following</c>). Needs a token.
    /// </summary>
    public bool Following { get; init; }

    /// <summary>
    /// Gets how many accounts to return (<c>limit</c>), or <see langword="null"/> (the default) for
    /// the server's default: 40 on Mastodon, at most 80.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Gets how many results to skip (<c>offset</c>), for the next page of results, or
    /// <see langword="null"/> (the default) for none.
    /// </summary>
    public int? Offset { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Resolve), Resolve ? true : null);
        query.Add(nameof(Following), Following ? true : null);
        query.Add(nameof(Limit), Limit);
        query.Add(nameof(Offset), Offset);
    }
}
