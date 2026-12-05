using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A report of an account to the server's moderators, for <see cref="ReportsApi.CreateAsync"/>.
/// A member left <see langword="null"/> (or an empty list) is not sent.
/// </summary>
public sealed record ReportParameters {
    /// <summary>Gets the ID of the account reported (<c>account_id</c>).</summary>
    public required string AccountId { get; init; }

    /// <summary>
    /// Gets the IDs of the account's posts to attach, so the moderators see what the report is
    /// about (<c>status_ids</c>), or <see langword="null"/> (the default) for none.
    /// </summary>
    public IReadOnlyList<string>? StatusIds { get; init; }

    /// <summary>
    /// Gets the IDs of the account's collections to attach (<c>collection_ids</c>), or
    /// <see langword="null"/> (the default) for none. Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public IReadOnlyList<string>? CollectionIds { get; init; }

    /// <summary>
    /// Gets why the account is reported, in the user's words (<c>comment</c>), or
    /// <see langword="null"/> (the default) for no comment. Mastodon takes at most 1,000
    /// characters by default.
    /// </summary>
    public string? Comment { get; init; }

    /// <summary>
    /// Gets whether to forward the report to the moderators of the reported account's own server,
    /// when it is on another server (<c>forward</c>), or <see langword="null"/> (the default) to
    /// leave it to the server, which does not forward it. Mastodon 2.3.
    /// </summary>
    public bool? Forward { get; init; }

    /// <summary>
    /// Gets the kind of report (<c>category</c>), or <see langword="null"/> (the default) to leave
    /// it to the server: <see cref="ReportCategory.Violation"/> when <see cref="RuleIds"/> is given,
    /// otherwise <see cref="ReportCategory.Other"/>. Mastodon 3.5.
    /// </summary>
    public ReportCategory? Category { get; init; }

    /// <summary>
    /// Gets the IDs of the server's rules the account broke (<c>rule_ids</c>), from
    /// <see cref="InstanceApi.GetRulesAsync"/>, for a <see cref="ReportCategory.Violation"/> report,
    /// or <see langword="null"/> (the default) for none. Mastodon 3.5.
    /// </summary>
    public IReadOnlyList<string>? RuleIds { get; init; }

    internal ReportBody ToBody() => new() {
        AccountId = AccountId,
        StatusIds = StatusIds is { Count: > 0 } ? StatusIds : null,
        CollectionIds = CollectionIds is { Count: > 0 } ? CollectionIds : null,
        Comment = Comment,
        Forward = Forward,
        Category = Category is { Value: not null } ? Category : null,
        RuleIds = RuleIds is { Count: > 0 } ? RuleIds : null,
    };
}
