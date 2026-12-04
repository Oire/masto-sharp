using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// A report as the server's moderators see it: who filed it, about whom, the posts and rules it
/// names, and who handles it.
/// </summary>
public sealed record AdminReport {
    /// <summary>Gets the report's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the report is resolved.</summary>
    public bool ActionTaken { get; init; }

    /// <summary>
    /// Gets when the report was resolved, or <see langword="null"/> while it is not.
    /// </summary>
    public DateTimeOffset? ActionTakenAt { get; init; }

    /// <summary>Gets why the report was filed. Mastodon 3.5.</summary>
    public ReportCategory Category { get; init; }

    /// <summary>Gets the reporter's comment, which may be empty.</summary>
    public string Comment { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets whether the report was forwarded to the reported account's own server. Mastodon 4.0.
    /// </summary>
    public bool Forwarded { get; init; }

    /// <summary>Gets when the report was filed.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets when the report last changed.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Gets the account that filed the report.</summary>
    public AdminAccount Account { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the reported account.</summary>
    public AdminAccount TargetAccount { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the moderator the report is assigned to, or <see langword="null"/> when it is assigned
    /// to no one.
    /// </summary>
    public AdminAccount? AssignedAccount { get; init; }

    /// <summary>
    /// Gets the moderator who resolved the report, or <see langword="null"/> while it is not
    /// resolved.
    /// </summary>
    public AdminAccount? ActionTakenByAccount { get; init; }

    /// <summary>Gets the posts attached to the report. Empty when there are none.</summary>
    public IReadOnlyList<Status> Statuses { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the server's rules the report says were broken. Empty when there are none. Mastodon
    /// 3.5.
    /// </summary>
    public IReadOnlyList<InstanceRule> Rules { get; init => field = value ?? []; } = [];
}
