namespace Oire.MastoSharp.Models;

/// <summary>A server's Web Push key (<see cref="InstanceConfiguration.Vapid"/>). Mastodon 4.3.</summary>
public sealed record InstanceVapid {
    /// <summary>Gets the server's VAPID public key, the same as a push subscription's server key.</summary>
    public string PublicKey { get; init => field = value ?? string.Empty; } = string.Empty;
}
