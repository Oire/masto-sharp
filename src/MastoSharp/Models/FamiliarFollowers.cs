namespace Oire.MastoSharp.Models;

/// <summary>
/// The accounts the signed-in user follows that also follow a given account. Mastodon 3.5
/// (<see cref="Servers.ServerFeature.FamiliarFollowers"/>).
/// </summary>
public sealed record FamiliarFollowers {
    /// <summary>Gets the ID of the account they follow.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the accounts the user follows that follow it. Empty when there are none.
    /// </summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];
}
