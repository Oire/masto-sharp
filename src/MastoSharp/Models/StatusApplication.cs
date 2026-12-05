namespace Oire.MastoSharp.Models;

/// <summary>The application a status was posted from, as a status names it.</summary>
public sealed record StatusApplication {
    /// <summary>Gets the application's name.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the application's website, or <see langword="null"/> when it has none.
    /// </summary>
    public string? Website { get; init; }
}
