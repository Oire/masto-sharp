namespace Oire.MastoSharp.Admin;

/// <summary>The sign-ups tried with a blocked e-mail domain on one day.</summary>
public sealed record AdminEmailDomainBlockHistory {
    /// <summary>Gets the day, at midnight UTC.</summary>
    public DateTimeOffset Day { get; init; }

    /// <summary>Gets how many accounts tried to sign up with the domain that day.</summary>
    public long Accounts { get; init; }

    /// <summary>Gets how many IP addresses tried to sign up with the domain that day.</summary>
    public long Uses { get; init; }
}
