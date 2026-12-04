using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// Which interaction requests to read, for <see cref="InteractionRequestsApi.GetAsync"/>. By
/// default every kind, with every post.
/// </summary>
public sealed record InteractionRequestParameters {
    /// <summary>
    /// Gets the ID of the one post whose requests to read (<c>status_id</c>), or
    /// <see langword="null"/> (the default) for every post.
    /// </summary>
    public string? StatusId { get; init; }

    /// <summary>
    /// Gets whether to include favorites waiting for approval (sent only when
    /// <see langword="false"/>). <see langword="true"/> by default.
    /// </summary>
    public bool Favorites { get; init; } = true;

    /// <summary>
    /// Gets whether to include replies waiting for approval (<c>replies</c>, sent only when
    /// <see langword="false"/>). <see langword="true"/> by default.
    /// </summary>
    public bool Replies { get; init; } = true;

    /// <summary>
    /// Gets whether to include reblogs (boosts) waiting for approval (<c>reblogs</c>, sent only
    /// when <see langword="false"/>). <see langword="true"/> by default.
    /// </summary>
    public bool Reblogs { get; init; } = true;

    internal void AddTo(QueryBuilder query, string parameterName) {
        if (!Favorites && !Replies && !Reblogs) {
            throw new ArgumentException(
                "At least one of favorites, replies and reblogs must be included.", parameterName);
        }

        query.Add(nameof(StatusId), string.IsNullOrEmpty(StatusId) ? null : StatusId)
            .Add(WireNames.Favorites, Favorites ? null : false)
            .Add(nameof(Replies), Replies ? null : false)
            .Add(nameof(Reblogs), Reblogs ? null : false);
    }
}
