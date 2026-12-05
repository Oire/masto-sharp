namespace Oire.MastoSharp.Api;

/// <summary>
/// Which kind of result a search returns (<see cref="SearchParameters.Type"/>).
/// </summary>
public enum SearchType {
    /// <summary>Accounts alone (<c>accounts</c>).</summary>
    Accounts,

    /// <summary>Hashtags alone (<c>hashtags</c>).</summary>
    Hashtags,

    /// <summary>
    /// Statuses alone (<c>statuses</c>). Mastodon finds statuses only where its full-text search
    /// is set up.
    /// </summary>
    Statuses,
}
