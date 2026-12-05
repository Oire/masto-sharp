namespace Oire.MastoSharp.Models;

/// <summary>A role the server shows on a local account's profile, such as <c>Moderator</c>.</summary>
public sealed record AccountRole {
    /// <summary>Gets the role's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the role's name.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the role's color, as a hex code such as <c>#ff3838</c>, or an empty string when it
    /// has none.
    /// </summary>
    public string Color { get; init => field = value ?? string.Empty; } = string.Empty;
}
