namespace Oire.MastoSharp.Models;

/// <summary>
/// A role on the server, with its permissions: what the signed-in user's own account carries in
/// <see cref="CredentialAccount.Role"/>. Mastodon 4.0. A profile shows the shorter
/// <see cref="AccountRole"/>.
/// </summary>
public sealed record Role {
    /// <summary>Gets the role's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the role's name, empty for the role every user has.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the role's color, as a hex code such as <c>#ff3838</c>, or an empty string when it
    /// has none.
    /// </summary>
    public string Color { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the role's permissions: a bit mask written as a decimal number, which may be larger
    /// than a 64-bit integer holds, so it stays a string. <c>0</c> means no special permission;
    /// bit <c>0x1</c> (administrator) grants every permission.
    /// </summary>
    public string Permissions { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the role is shown as a badge on its users' profiles.</summary>
    public bool Highlighted { get; init; }

    /// <summary>
    /// Gets how many collections the role's users may create, or <see langword="null"/> when the
    /// server did not say (before Mastodon 4.6, <see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public int? CollectionLimit { get; init; }
}
