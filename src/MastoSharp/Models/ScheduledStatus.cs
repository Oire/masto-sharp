namespace Oire.MastoSharp.Models;

/// <summary>
/// A status scheduled to be posted later: what the server answers to a post with a time
/// (<see cref="Api.StatusesApi.ScheduleAsync"/>). Mastodon 2.7
/// (<see cref="Servers.ServerFeature.ScheduledStatuses"/>).
/// </summary>
public sealed record ScheduledStatus {
    /// <summary>Gets the scheduled status's ID: a string, not always a number.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the status is to be posted.</summary>
    public DateTimeOffset ScheduledAt { get; init; }

    /// <summary>Gets the parameters the status is to be posted with.</summary>
    public ScheduledStatusParams Params { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the media to be attached. Empty when there is none.</summary>
    public IReadOnlyList<MediaAttachment> MediaAttachments { get; init => field = value ?? []; } = [];
}
