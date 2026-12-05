using System.Text;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Push;

/// <summary>
/// A new Web Push subscription, for <see cref="PushApi.SubscribeAsync"/>: where the server pushes
/// to, the keys it encrypts with, and which notifications it pushes. <see cref="WebPushKeys"/>
/// makes the keys. <see cref="ToString"/> leaves the auth secret out.
/// </summary>
public sealed record PushSubscriptionParameters {
    /// <summary>
    /// Gets the address the server sends each push to (<c>subscription[endpoint]</c>): a push
    /// service's, as a platform gives it to an app, or a relay's.
    /// </summary>
    public required Uri Endpoint { get; init; }

    /// <summary>
    /// Gets the receiver's P-256 public key, base64url (<c>subscription[keys][p256dh]</c>):
    /// <see cref="WebPushKeys.PublicKey"/>.
    /// </summary>
    public required string P256dh { get; init; }

    /// <summary>
    /// Gets the receiver's 16-byte auth secret, base64url (<c>subscription[keys][auth]</c>):
    /// <see cref="WebPushKeys.AuthSecret"/>.
    /// </summary>
    public required string Auth { get; init; }

    /// <summary>
    /// Gets whether the server encrypts pushes as RFC 8291 says (<c>aes128gcm</c>) rather than as
    /// the older draft did (<c>aesgcm</c>); <see langword="false"/> by default, as on the server.
    /// Mastodon 4.4 (<see cref="ServerFeature.StandardWebPush"/>); an older server ignores it and
    /// uses the draft. <see cref="WebPushDecryptor"/> reads both.
    /// </summary>
    public bool Standard { get; init; }

    /// <summary>
    /// Gets which notifications are pushed, or <see langword="null"/> (the default) for none: the
    /// server pushes only the types turned on.
    /// </summary>
    public PushAlerts? Alerts { get; init; }

    /// <summary>
    /// Gets whose notifications are pushed, or <see langword="null"/> (the default) for the
    /// server's default, <see cref="PushPolicy.All"/>. Mastodon 3.4.
    /// </summary>
    public PushPolicy? Policy { get; init; }

    internal PushSubscriptionBody ToBody() => new() {
        Subscription = new() {
            Endpoint = Endpoint.AbsoluteUri,
            Keys = new() { P256dh = P256dh, Auth = Auth },
            Standard = Standard ? true : null,
        },
        Data = PushDataBody.Create(Alerts, Policy),
    };

    // The auth secret stays out of ToString, so it never reaches a log.
    private bool PrintMembers(StringBuilder builder) {
        builder.Append($"{nameof(Endpoint)} = {Endpoint}, {nameof(P256dh)} = {P256dh}, {nameof(Standard)} = {Standard}, ");
        builder.Append($"{nameof(Alerts)} = {Alerts}, {nameof(Policy)} = {Policy}");

        return true;
    }
}
