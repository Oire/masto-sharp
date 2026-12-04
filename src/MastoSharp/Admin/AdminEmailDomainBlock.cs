namespace Oire.MastoSharp.Admin;

/// <summary>
/// An e-mail domain no one may sign up with, or, with <see cref="AllowWithApproval"/>, only with
/// a moderator's approval (<see cref="AdminEmailDomainBlocksApi"/>). Mastodon 4.0.
/// </summary>
public sealed record AdminEmailDomainBlock {
    /// <summary>Gets the block's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the blocked e-mail domain.</summary>
    public string Domain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the domain was blocked.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Gets the sign-ups tried with the domain on each recent day (usually the past week), newest
    /// first. Empty when the server sent none.
    /// </summary>
    public IReadOnlyList<AdminEmailDomainBlockHistory> History { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether a sign-up with the domain waits for a moderator's approval rather than being
    /// refused. Mastodon 4.3; <see langword="false"/> when the server did not say.
    /// </summary>
    public bool AllowWithApproval { get; init; }
}
