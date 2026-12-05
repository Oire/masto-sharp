namespace Oire.MastoSharp.Admin;

/// <summary>
/// The users who signed up in one period, and how many of them were active in it and in each
/// period after (<see cref="AdminMetricsApi.GetRetentionAsync"/>). Mastodon 3.5.
/// </summary>
public sealed record AdminCohort {
    /// <summary>Gets when the period the users signed up in starts, at midnight UTC.</summary>
    public DateTimeOffset Period { get; init; }

    /// <summary>Gets how long each period is.</summary>
    public AdminCohortFrequency Frequency { get; init; }

    /// <summary>
    /// Gets the users' activity in each period from <see cref="Period"/> on, the earliest first.
    /// </summary>
    public IReadOnlyList<AdminCohortData> Data { get; init => field = value ?? []; } = [];
}
