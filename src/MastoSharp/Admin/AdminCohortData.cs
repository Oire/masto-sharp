namespace Oire.MastoSharp.Admin;

/// <summary>How many of an <see cref="AdminCohort"/>'s users were active in one period.</summary>
public sealed record AdminCohortData {
    /// <summary>Gets when the period starts, at midnight UTC.</summary>
    public DateTimeOffset Date { get; init; }

    /// <summary>
    /// Gets the share of the cohort's users active in the period, from 0 to 1.
    /// </summary>
    public double Rate { get; init; }

    /// <summary>Gets how many of the cohort's users were active in the period.</summary>
    public long Value { get; init; }
}
