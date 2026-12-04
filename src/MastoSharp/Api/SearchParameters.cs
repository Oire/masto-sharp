using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// How to search, for <see cref="SearchApi.SearchAsync"/>. Each flag is sent only when
/// <see langword="true"/>, and every other member only when it is set.
/// </summary>
/// <remarks>
/// A search pages by <see cref="Offset"/>, not by the <c>Link</c> header: the next page of a kind
/// of result is the same search with <see cref="Offset"/> moved on by the number of results
/// already read, which is clearest with <see cref="Type"/> set to that kind.
/// </remarks>
public sealed record SearchParameters {
    /// <summary>
    /// Gets the kind of result to return (<c>type</c>), or <see langword="null"/> (the default)
    /// for accounts, statuses and hashtags alike.
    /// </summary>
    public SearchType? Type { get; init; }

    /// <summary>
    /// Gets whether to look the query up through WebFinger or by its address when it is an
    /// account's full handle or a status's address the server does not know yet (<c>resolve</c>).
    /// Mastodon answers it without a token with a 401.
    /// </summary>
    public bool Resolve { get; init; }

    /// <summary>
    /// Gets whether to find only accounts the user follows (<c>following</c>). Needs a token.
    /// </summary>
    public bool Following { get; init; }

    /// <summary>
    /// Gets the ID of the account whose statuses alone to search (<c>account_id</c>), or
    /// <see langword="null"/> (the default) for every account's.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>
    /// Gets whether to leave out hashtags the server's moderators have not reviewed
    /// (<c>exclude_unreviewed</c>), as an autocomplete would.
    /// </summary>
    public bool ExcludeUnreviewed { get; init; }

    /// <summary>
    /// Gets the ID results must be older than (<c>max_id</c>), or <see langword="null"/> (the
    /// default) for no bound.
    /// </summary>
    public string? MaxId { get; init; }

    /// <summary>
    /// Gets the ID results must be newer than (<c>min_id</c>), or <see langword="null"/> (the
    /// default) for no bound.
    /// </summary>
    public string? MinId { get; init; }

    /// <summary>
    /// Gets how many results of each kind to return (<c>limit</c>), or <see langword="null"/>
    /// (the default) for the server's default: 20 on Mastodon, at most 40.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Gets how many results to skip (<c>offset</c>), for the next page of results, or
    /// <see langword="null"/> (the default) for none. Mastodon answers it without a token with a
    /// 401.
    /// </summary>
    public int? Offset { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Type), Type is { } type ? QueryBuilder.WireName(type.ToString()) : null);
        query.Add(nameof(Resolve), Resolve ? true : null);
        query.Add(nameof(Following), Following ? true : null);
        query.Add(nameof(AccountId), AccountId);
        query.Add(nameof(ExcludeUnreviewed), ExcludeUnreviewed ? true : null);
        query.Add(nameof(MaxId), MaxId);
        query.Add(nameof(MinId), MinId);
        query.Add(nameof(Limit), Limit);
        query.Add(nameof(Offset), Offset);
    }
}
