namespace Oire.MastoSharp.Models;

/// <summary>
/// A hashtag in its shortest form, its name and its page, as a <see cref="Collection"/> carries
/// it. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
/// </summary>
public sealed record ShallowTag {
    /// <summary>Gets the hashtag, without the <c>#</c>.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the hashtag's page on the server.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;
}
