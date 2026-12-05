namespace Oire.MastoSharp.Admin;

/// <summary>The value of an <see cref="AdminMeasure"/> on one day.</summary>
public sealed record AdminMeasureData {
    /// <summary>Gets the day, at midnight UTC.</summary>
    public DateTimeOffset Date { get; init; }

    /// <summary>Gets the value that day.</summary>
    public long Value { get; init; }
}
