namespace Oire.MastoSharp.Models;

/// <summary>
/// What a search found (<see cref="Api.SearchApi.SearchAsync"/>), by kind. A kind not asked for,
/// or with nothing found, is empty.
/// </summary>
public sealed record SearchResults {
    /// <summary>Gets the accounts found.</summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];

    /// <summary>Gets the statuses found.</summary>
    public IReadOnlyList<Status> Statuses { get; init => field = value ?? []; } = [];

    /// <summary>Gets the hashtags found.</summary>
    public IReadOnlyList<Tag> Hashtags { get; init => field = value ?? []; } = [];
}
