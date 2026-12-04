namespace Oire.MastoSharp.Models;

/// <summary>A server's privacy policy (<see cref="Api.InstanceApi.GetPrivacyPolicyAsync"/>). Mastodon 4.0.</summary>
public sealed record PrivacyPolicy {
    /// <summary>Gets when the policy last changed.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Gets the policy (HTML, untrusted).</summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;
}
