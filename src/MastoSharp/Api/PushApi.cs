using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Web Push subscriptions: the server pushes the user's notifications, encrypted, to an address
/// the application gives. Mastodon 2.4 (<see cref="ServerFeature.WebPush"/>). Reached through
/// <see cref="MastodonClient.Push"/>; every method needs a token with the <c>push</c> scope.
/// </summary>
/// <remarks>
/// <para>
/// Who needs this: an application with an endpoint that receives pushes, such as a mobile app
/// (through its platform's push service), or a relay that a desktop application polls. A desktop
/// application that stays connected streams the notifications instead
/// (<see cref="MastodonClient.Streaming"/>).
/// </para>
/// <para>
/// Each access token has one subscription at most, as Mastodon keeps them: subscribing again
/// replaces it, and another account is another token, so another subscription.
/// <see cref="WebPushKeys"/> makes the keys a subscription needs, and
/// <see cref="WebPushDecryptor"/> reads the pushes.
/// </para>
/// </remarks>
public sealed class PushApi {
    private const string SubscriptionPath = "/api/v1/push/subscription";

    private readonly MastodonClient client;

    internal PushApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Subscribes the token to Web Push (<c>POST /api/v1/push/subscription</c>), replacing its
    /// subscription if it has one. Mastodon 2.4 (<see cref="ServerFeature.WebPush"/>).
    /// </summary>
    /// <param name="parameters">The endpoint, the keys, and which notifications to push.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new subscription, with the server's key.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The endpoint is not an absolute URI, or the public key or the auth secret is empty.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The token lacks the <c>push</c> scope.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the endpoint or the keys (Mastodon 4.3 checks them).
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<WebPushSubscription> SubscribeAsync(PushSubscriptionParameters parameters,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        if (parameters.Endpoint is not { IsAbsoluteUri: true }) {
            throw new ArgumentException("The push endpoint must be an absolute URI.", nameof(parameters));
        }

        if (string.IsNullOrWhiteSpace(parameters.P256dh) || string.IsNullOrWhiteSpace(parameters.Auth)) {
            throw new ArgumentException("A push subscription needs the public key and the auth secret.", nameof(parameters));
        }

        return client.Http.SendJsonAsync(
            HttpMethod.Post, SubscriptionPath, parameters.ToBody(), InternalJsonContext.Default.PushSubscriptionBody,
            MastodonJsonContext.Default.WebPushSubscription, cancellationToken);
    }

    /// <summary>
    /// Gets the token's Web Push subscription (<c>GET /api/v1/push/subscription</c>). Mastodon 2.4
    /// (<see cref="ServerFeature.WebPush"/>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The subscription.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The token lacks the <c>push</c> scope.</exception>
    /// <exception cref="MastodonNotFoundException">The token has no subscription.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<WebPushSubscription> GetAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            SubscriptionPath, query: null, MastodonJsonContext.Default.WebPushSubscription, cancellationToken);

    /// <summary>
    /// Changes which notifications the token's subscription pushes
    /// (<c>PUT /api/v1/push/subscription</c>). Mastodon 2.4 (<see cref="ServerFeature.WebPush"/>).
    /// The endpoint and the keys cannot change: for new ones, subscribe again.
    /// </summary>
    /// <remarks>
    /// The update replaces the alerts and the policy as a whole: an alert left
    /// <see langword="null"/> is off afterwards, and a <see langword="null"/> policy is the server's
    /// default, <see cref="PushPolicy.All"/>. To change one flag, pass the subscription's
    /// <see cref="WebPushSubscription.Alerts"/> with that flag changed
    /// (<c>subscription.Alerts with { Poll = true }</c>), and its policy.
    /// </remarks>
    /// <param name="alerts">Which notifications to push.</param>
    /// <param name="policy">
    /// Whose notifications to push, or <see langword="null"/> (the default) for
    /// <see cref="PushPolicy.All"/>. Mastodon 3.4.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The subscription as changed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="alerts"/> is <see langword="null"/>.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The token lacks the <c>push</c> scope.</exception>
    /// <exception cref="MastodonNotFoundException">The token has no subscription.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<WebPushSubscription> UpdateAsync(PushAlerts alerts, PushPolicy? policy = null,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(alerts);

        var body = new PushUpdateBody { Data = PushDataBody.Create(alerts, policy) ?? new() };

        return client.Http.SendJsonAsync(
            HttpMethod.Put, SubscriptionPath, body, InternalJsonContext.Default.PushUpdateBody,
            MastodonJsonContext.Default.WebPushSubscription, cancellationToken);
    }

    /// <summary>
    /// Removes the token's Web Push subscription (<c>DELETE /api/v1/push/subscription</c>), so the
    /// server stops pushing. Mastodon 2.4 (<see cref="ServerFeature.WebPush"/>). Removing a
    /// subscription that does not exist succeeds too.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the subscription is removed.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonForbiddenException">The token lacks the <c>push</c> scope.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task UnsubscribeAsync(CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, SubscriptionPath, query: null, content: null, cancellationToken);
}
