namespace Oire.MastoSharp.Models;

/// <summary>
/// The focal point of an image, which a client keeps in view when it crops a thumbnail. Each
/// coordinate runs from -1.0 to 1.0, with 0 at the center: <see cref="X"/> from left to right,
/// <see cref="Y"/> from bottom to top.
/// </summary>
public sealed record MediaFocus {
    /// <summary>Gets the horizontal coordinate, from -1.0 (left) to 1.0 (right).</summary>
    public double X { get; init; }

    /// <summary>Gets the vertical coordinate, from -1.0 (bottom) to 1.0 (top).</summary>
    public double Y { get; init; }
}
