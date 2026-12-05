namespace Oire.MastoSharp.Models;

/// <summary>
/// A server's custom emoji, written <c>:shortcode:</c> in text, which a client replaces with the
/// image.
/// </summary>
public sealed record CustomEmoji {
    /// <summary>Gets the emoji's name, without the colons around it.</summary>
    public string Shortcode { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the emoji's image, which may be animated.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of a still copy of the image.</summary>
    public string StaticUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the emoji is listed in the server's emoji picker.</summary>
    public bool VisibleInPicker { get; init; }

    /// <summary>
    /// Gets the category the picker sorts the emoji under, or <see langword="null"/> when it has
    /// none.
    /// </summary>
    public string? Category { get; init; }
}
