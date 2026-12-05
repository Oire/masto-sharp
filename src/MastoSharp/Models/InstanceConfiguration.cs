namespace Oire.MastoSharp.Models;

/// <summary>
/// A server's limits and the addresses a client needs (<see cref="Instance.Configuration"/>). A limit is <see
/// langword="null"/> when the server did not send it.
/// </summary>
public sealed record InstanceConfiguration {
    /// <summary>Gets the addresses a client needs.</summary>
    public InstanceUrls Urls { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the server's Web Push key, or <see langword="null"/> when the server sent none (before Mastodon 4.3).
    /// </summary>
    public InstanceVapid? Vapid { get; init; }

    /// <summary>Gets the limits on accounts.</summary>
    public InstanceAccountsConfiguration Accounts { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the limits on posts, and the post formats some servers accept.</summary>
    public InstanceStatusesConfiguration Statuses { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the limits on media.</summary>
    public InstanceMediaAttachmentsConfiguration MediaAttachments { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the limits on polls.</summary>
    public InstancePollsConfiguration Polls { get; init => field = value ?? new(); } = new();

    /// <summary>Gets whether the server translates posts.</summary>
    public InstanceTranslationConfiguration Translation { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets who may read the server's public, hashtag and trending link feeds, or <see langword="null"/> when the
    /// server did not say (before Mastodon 4.5).
    /// </summary>
    public InstanceTimelinesAccess? TimelinesAccess { get; init; }

    /// <summary>Gets whether the server federates only with the servers it allows. Mastodon 4.4.</summary>
    public bool LimitedFederation { get; init; }

    /// <summary>
    /// Gets the limits on collections, or <see langword="null"/> when the server sent none (before Mastodon 5.0).
    /// </summary>
    public InstanceCollectionsConfiguration? Collections { get; init; }
}
