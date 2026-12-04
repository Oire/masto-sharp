namespace Oire.MastoSharp.Models;

/// <summary>
/// The signed-in user's own account: everything an <see cref="Account"/> has, and what only its
/// owner sees: the profile as written and the posting defaults, the role with its permissions and,
/// on Mastodon 5.0, whether the account can use the API yet.
/// </summary>
public sealed record CredentialAccount: Account {
    /// <summary>Gets the profile as the user wrote it, and their posting defaults.</summary>
    public AccountSource Source { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the user's role on the server, with its permissions, or <see langword="null"/> when
    /// the server sent none (before Mastodon 4.0, and other servers).
    /// </summary>
    public Role? Role { get; init; }

    /// <summary>
    /// Gets whether the account can use the API yet, and if not, why; or <see langword="null"/>
    /// when the server did not say (before Mastodon 5.0, <see cref="Servers.ServerFeature.AccountState"/>).
    /// </summary>
    public AccountState? State { get; init; }
}
