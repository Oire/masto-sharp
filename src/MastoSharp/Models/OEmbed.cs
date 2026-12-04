namespace Oire.MastoSharp.Models;

/// <summary>
/// A post's oEmbed preview, for embedding it in a web page (<see cref="Api.InstanceApi.GetOEmbedAsync"/>).
/// </summary>
public sealed record OEmbed {
    /// <summary>Gets the oEmbed type, <c>rich</c>.</summary>
    public string Type { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the oEmbed version, <c>1.0</c>.</summary>
    public string Version { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the preview's title.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the author's display name.</summary>
    public string AuthorName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the author's profile.</summary>
    public string AuthorUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the server's name.</summary>
    public string ProviderName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the server's address.</summary>
    public string ProviderUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how long the preview may be cached, in seconds, or <see langword="null"/>.</summary>
    public long? CacheAge { get; init; }

    /// <summary>Gets the HTML to embed (an <c>iframe</c> and a script; untrusted).</summary>
    public string Html { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the width of the embedded frame, in pixels, or <see langword="null"/>.</summary>
    public int? Width { get; init; }

    /// <summary>Gets the height of the embedded frame, in pixels, or <see langword="null"/>.</summary>
    public int? Height { get; init; }
}
