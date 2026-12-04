namespace Oire.MastoSharp.Admin;

/// <summary>One item of an <see cref="AdminDimension"/>, such as one language and its use.</summary>
/// <remarks>
/// <see cref="HumanKey"/> and <see cref="HumanValue"/> are written by the server, in the language of
/// its own settings, for display as they are.
/// </remarks>
public sealed record AdminDimensionData {
    /// <summary>Gets the item's key, such as a language code or a domain.</summary>
    public string Key { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the item's name for people, such as the language's name.</summary>
    public string HumanKey { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the item's value: a count for most keys, a number of bytes for
    /// <see cref="AdminDimensionKey.SpaceUsage"/>, a version for
    /// <see cref="AdminDimensionKey.SoftwareVersions"/>.
    /// </summary>
    public string Value { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the unit of <see cref="Value"/>, such as <c>bytes</c>, or <see langword="null"/> when it
    /// has none.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    /// Gets <see cref="Value"/> written for people, such as <c>46.2 GB</c>, or
    /// <see langword="null"/> when the server sent none.
    /// </summary>
    public string? HumanValue { get; init; }
}
