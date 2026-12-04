namespace Oire.MastoSharp.Admin;

/// <summary>
/// Quantitative data about the server for one key over a period, such as its new users, in total
/// and for each day (<see cref="AdminMetricsApi.GetMeasuresAsync"/>). Mastodon 3.5.
/// </summary>
public sealed record AdminMeasure {
    /// <summary>Gets which data this is.</summary>
    public AdminMeasureKey Key { get; init; }

    /// <summary>
    /// Gets the unit of the values, such as <c>bytes</c>, or <see langword="null"/> for a count.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>Gets the total over the period.</summary>
    public long Total { get; init; }

    /// <summary>
    /// Gets <see cref="Total"/> written for people, such as <c>1.2 GB</c>, or
    /// <see langword="null"/> when the server sent none (it does for a measure with a
    /// <see cref="Unit"/>).
    /// </summary>
    public string? HumanValue { get; init; }

    /// <summary>
    /// Gets the total over the period of the same length just before, or <see langword="null"/>
    /// when the server sent none.
    /// </summary>
    public long? PreviousTotal { get; init; }

    /// <summary>Gets the value for each day of the period, the earliest first.</summary>
    public IReadOnlyList<AdminMeasureData> Data { get; init => field = value ?? []; } = [];
}
