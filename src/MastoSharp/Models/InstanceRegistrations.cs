using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Models;

/// <summary>How new users sign up on a server (<see cref="Instance.Registrations"/>).</summary>
public sealed record InstanceRegistrations {
    /// <summary>Gets whether the server takes new users.</summary>
    public bool Enabled { get; init; }

    /// <summary>Gets whether a moderator must approve each new user.</summary>
    public bool ApprovalRequired { get; init; }

    /// <summary>
    /// Gets the message (HTML, untrusted) the server shows while it takes no new users, or <see langword="null"/>.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Gets the youngest age a new user may be, or <see langword="null"/> when the server sets none. Mastodon 4.4.
    /// </summary>
    public int? MinAge { get; init; }

    /// <summary>
    /// Gets whether a new user must say why they want to join, or <see langword="null"/> when the server did not say.
    /// Mastodon 4.4.
    /// </summary>
    public bool? ReasonRequired { get; init; }

    /// <summary>
    /// Gets whether the server takes sign-ups through OAuth (<see cref="Auth.OAuthPrompt.Create"/>, <see
    /// cref="Servers.ServerFeature.OAuthSignUp"/>). Mastodon 5.0.
    /// </summary>
    [JsonPropertyName("oauth")]
    public bool OAuth { get; init; }

    /// <summary>
    /// Gets the address where users sign up, when the server signs them up elsewhere, or <see langword="null"/>.
    /// Mastodon 4.2.
    /// </summary>
    public string? Url { get; init; }
}
