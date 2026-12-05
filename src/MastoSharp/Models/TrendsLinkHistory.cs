namespace Oire.MastoSharp.Models;

/// <summary>How much a trending link was shared on one day.</summary>
public sealed record TrendsLinkHistory {
    /// <summary>Gets the day, at midnight UTC.</summary>
    public DateTimeOffset Day { get; init; }

    /// <summary>Gets how many statuses shared the link that day.</summary>
    public long Uses { get; init; }

    /// <summary>Gets how many accounts shared the link that day.</summary>
    public long Accounts { get; init; }
}
