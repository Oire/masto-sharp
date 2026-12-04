using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A list's title and settings, for <see cref="ListsApi.CreateAsync"/> and
/// <see cref="ListsApi.UpdateAsync"/>. A setting left <see langword="null"/> is not sent: a new
/// list gets the server's default, and a list being changed keeps what it has.
/// </summary>
public sealed record ListParameters {
    /// <summary>Gets the list's title (<c>title</c>).</summary>
    public required string Title { get; init; }

    /// <summary>
    /// Gets which replies the list's timeline shows (<c>replies_policy</c>), or
    /// <see langword="null"/> (the default) to leave it to the server, which gives a new list
    /// <see cref="ListRepliesPolicy.List"/> on Mastodon. Mastodon 3.3.
    /// </summary>
    public ListRepliesPolicy? RepliesPolicy { get; init; }

    /// <summary>
    /// Gets whether the list's members are left out of the home timeline, so their posts show
    /// only in the list (<c>exclusive</c>), or <see langword="null"/> (the default) to leave it to
    /// the server, which makes a new list not exclusive. Mastodon 4.2
    /// (<see cref="Servers.ServerFeature.ExclusiveLists"/>).
    /// </summary>
    public bool? Exclusive { get; init; }

    internal ListBody ToBody() => new() {
        Title = Title,
        RepliesPolicy = RepliesPolicy is { Value: not null } ? RepliesPolicy : null,
        Exclusive = Exclusive,
    };
}
