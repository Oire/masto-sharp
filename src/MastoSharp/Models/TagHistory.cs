namespace Oire.MastoSharp.Models;

/// <summary>How much a hashtag was used on one day.</summary>
public sealed record TagHistory {
    /// <summary>Gets the day, at midnight UTC.</summary>
    public DateTimeOffset Day { get; init; }

    /// <summary>Gets how many statuses used the hashtag that day.</summary>
    public long Uses { get; init; }

    /// <summary>Gets how many accounts used the hashtag that day.</summary>
    public long Accounts { get; init; }
}
