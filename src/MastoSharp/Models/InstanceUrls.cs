namespace Oire.MastoSharp.Models;

/// <summary>The addresses a client needs (<see cref="InstanceConfiguration.Urls"/>).</summary>
public sealed record InstanceUrls {
    /// <summary>Gets the streaming API's WebSocket address, or an empty string when the server sent none.</summary>
    public string Streaming { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the server's status page, or <see langword="null"/> when it has none. Mastodon 4.1.
    /// </summary>
    public string? Status { get; init; }

    /// <summary>Gets the address of the server's about page, or <see langword="null"/>. Mastodon 4.4.</summary>
    public string? About { get; init; }

    /// <summary>Gets the address of the server's privacy policy, or <see langword="null"/>. Mastodon 4.4.</summary>
    public string? PrivacyPolicy { get; init; }

    /// <summary>
    /// Gets the address of the server's current terms of service, or <see langword="null"/> when it has none. Mastodon
    /// 4.4.
    /// </summary>
    public string? TermsOfService { get; init; }
}
