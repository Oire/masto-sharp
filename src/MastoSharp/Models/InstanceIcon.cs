namespace Oire.MastoSharp.Models;

/// <summary>One size of a server's icon (<see cref="Instance.Icon"/>). Mastodon 4.3.</summary>
public sealed record InstanceIcon {
    /// <summary>Gets the icon's address.</summary>
    public string Src { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the icon's size, as the width and height, such as <c>48x48</c>.</summary>
    public string Size { get; init => field = value ?? string.Empty; } = string.Empty;
}
