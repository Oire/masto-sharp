using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The Web Push subscription of the client's access token: where the server pushes, and which
/// notifications. Mastodon 2.4 (<see cref="ServerFeature.WebPush"/>). A token has at most one.
/// </summary>
public sealed record WebPushSubscription {
    /// <summary>
    /// Gets the subscription's ID: a string, though Mastodon sends a number, which it is read
    /// from.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address the server sends each push to.</summary>
    public string Endpoint { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets whether pushes are encrypted as RFC 8291 says (<c>aes128gcm</c>, <see langword="true"/>)
    /// or as the older draft did (<c>aesgcm</c>, <see langword="false"/>), or
    /// <see langword="null"/> when the server sent nothing: before Mastodon 4.4
    /// (<see cref="ServerFeature.StandardWebPush"/>), which always uses the draft.
    /// </summary>
    public bool? Standard { get; init; }

    /// <summary>Gets which notifications are pushed; a type the server did not list is off.</summary>
    public PushAlerts Alerts { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the server's public VAPID key, base64url, with which a push service checks that a push
    /// comes from the server. Mastodon 4.3 also gives it in the instance's
    /// <see cref="InstanceVapid.PublicKey"/>.
    /// </summary>
    public string ServerKey { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets whose notifications are pushed, whose <see cref="PushPolicy.Value"/> is
    /// <see langword="null"/> when the server sent none. Mastodon 3.4.
    /// </summary>
    public PushPolicy Policy { get; init; }
}
