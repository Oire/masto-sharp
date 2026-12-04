[![Build](https://github.com/Oire/masto-sharp/actions/workflows/dotnet.yml/badge.svg?branch=master)](https://github.com/Oire/masto-sharp/actions/workflows/dotnet.yml)
[![NuGet](https://img.shields.io/nuget/v/Oire.MastoSharp?logo=nuget&label=NuGet)](https://www.nuget.org/packages/Oire.MastoSharp)
[![License: Apache 2.0](https://img.shields.io/badge/license-Apache%202.0-blue)](https://github.com/Oire/masto-sharp/blob/master/LICENSE)

# MastoSharp

A Mastodon API client for .NET, written for what a full-featured client needs. It covers the
whole client API: sign-in and sign-up through OAuth, every timeline, notifications (plain and
grouped), posting with media, polls and quotes, threads, collections, announcements, streaming
with reconnection, the account, list and filter management around them, Web Push subscriptions
and the moderation (admin) API.

It works with Mastodon and its forks (glitch-soc, Hometown, Fedibird) and with the servers that
implement Mastodon's client API (GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET,
Sharkey, Pixelfed and others), covers the extensions those servers add, and tells you which
server you are talking to, so your application can offer only what that server supports.

The library has no user interface and no user-facing text. It is built on `HttpClient` and
`ClientWebSocket`, every model is source-generated System.Text.Json, every call is async and
takes a `CancellationToken`, a client is safe to share between threads, and the package is
trimming- and NativeAOT-compatible.

## Status

In development; the first release will be 1.0.0. Nothing is published on nuget.org yet, and
until 1.0.0 any public name may still change.

## Install

```
dotnet add package Oire.MastoSharp
```

Targets .NET 10.

## Usage

Every call is async and takes an optional `CancellationToken`, last. The examples below leave
it out. A runnable console sample that does all of this is in
[samples/MastoSharp.Samples.Cli](samples/README.md).

### Detecting the server

Start from what the user typed: a domain, a URL or a handle. `ServerDetector` follows NodeInfo,
host-meta and WebFinger to the host that serves the API, which may not be the handle's domain,
and tells you which software it runs.

```csharp
using Oire.MastoSharp;
using Oire.MastoSharp.Servers;

var server = await new ServerDetector().DetectAsync("@alice@example.com");

Console.WriteLine(server.Software);      // mastodon
Console.WriteLine(server.Version);       // 5.0.0
Console.WriteLine(server.ApiBaseUri);    // https://social.example.com/
Console.WriteLine(server.AccountDomain); // example.com
```

`ServerFeatures` answers whether that server supports a feature: `Supported`, `Unsupported`, or
`Unknown` for a server the library knows too little about, where trying the call and handling
the error is the way to find out.

```csharp
var grouped = ServerFeatures.Get(server, ServerFeature.GroupedNotifications); // Supported
var quotes = ServerFeatures.IsSupported(server, ServerFeature.QuotesWrite);     // true
```

A server that has NodeInfo but no Mastodon API, such as Misskey, is a
`MastodonApiNotSupportedException` naming its software.

### Signing in

Sign-in is OAuth with PKCE. A desktop client registers itself, sends the user to the server's
authorization page in the browser, and gets the code back through a redirect to a loopback
listener on `127.0.0.1`:

```csharp
using Oire.MastoSharp.Auth;

var authorization = new MastodonAuthorization();
var scopes = new OAuthScopes(OAuthScopes.Read, OAuthScopes.Write);

await using var listener = new LoopbackRedirectListener();
listener.Start();

var app = await authorization.RegisterAppAsync(server.ApiBaseUri, new AppRegistrationParameters {
    ClientName = "A desktop client",
    RedirectUris = [listener.RedirectUri],
    Scopes = scopes,
});
var metadata = await authorization.GetServerMetadataAsync(server.ApiBaseUri);
var request = MastodonAuthorization.CreateAuthorizationRequest(
    server.ApiBaseUri, app, listener.RedirectUri, scopes, metadata);

// Open request.Url in the user's browser; the listener waits for the redirect.
var code = await listener.WaitForCodeAsync(request.State);
var token = await authorization.ExchangeCodeAsync(app, request, code);

// Keep token.AccessToken in the system's credential store, never in a plain file.
```

The page the browser shows after the redirect is `listener.SuccessHtml` (and `ErrorHtml`), in
English unless you set your own. Where a loopback redirect cannot work, use the out-of-band
redirect: the server shows the user a code to paste into your app, and `ParseCode` takes either
that code or the whole address the browser ended on.

```csharp
var app = await authorization.RegisterAppAsync(server.ApiBaseUri, new AppRegistrationParameters {
    ClientName = "A desktop client",
    RedirectUris = [AuthorizationRequest.OutOfBandRedirectUri],
    Scopes = scopes,
});
var request = MastodonAuthorization.CreateAuthorizationRequest(
    server.ApiBaseUri, app, AuthorizationRequest.OutOfBandRedirectUri, scopes, metadata);

// Show request.Url, then ask the user for what the server showed them.
var code = MastodonAuthorization.ParseCode(pasted);
var token = await authorization.ExchangeCodeAsync(app, request, code);
```

An app, its token and the `AuthorizationRequest` are records; their secrets never appear in
their `ToString()`.

### Reading a timeline and a thread

A `MastodonClient` is one account on one server, and is safe to share between threads. Pass it
the detected server, so it does not detect it again.

```csharp
using Oire.MastoSharp.Models;

var client = new MastodonClient(
    server.ApiBaseUri, token.AccessToken, new MastodonClientOptions { Server = server });

var page = await client.Timelines.GetHomeAsync(paging: Paging.Latest(20));

foreach (var status in page.Items) {
    Console.WriteLine($"{status.Account.Acct}: {status.Content}");
}

if (page.Next is { } next) {
    var older = await client.Timelines.GetHomeAsync(paging: next);
}
```

`Page<T>.Next` (older items) and `Previous` (newer ones) come from the server's `Link` header;
pass them back as they are, since some lists page by IDs of their own. A post's content is
HTML. A boost is a status whose `Reblog` is the boosted post.

A thread is a post's context: the posts it replies to, oldest first, and the replies to it.

```csharp
var context = await client.Statuses.GetContextAsync("113598100000000001");

Console.WriteLine(context.Ancestors.Count);   // 1
Console.WriteLine(context.Descendants.Count); // 2
```

### Posting

`PostAsync` sends an idempotency key with every post, so a request sent twice after a dropped
connection posts once. Give your own key, such as the draft's ID, to keep that true when you
retry the call yourself:

```csharp
var posted = await client.Statuses.PostAsync(new PostStatusParameters {
    Text = "The night train was forty minutes late again.",
    Visibility = StatusVisibility.Unlisted,
    IdempotencyKey = "draft-42",
});
```

Media goes up first, with its description; `UploadAsync` waits until the server has processed
it. Then the post names it:

```csharp
using Oire.MastoSharp.Api;

await using var file = File.OpenRead("harbor.jpg");

var media = await client.Media.UploadAsync(new MediaUpload {
    Content = file,
    FileName = "harbor.jpg",
    ContentType = "image/jpeg",
    Description = "Fishing boats moored in a small harbor at dawn, with mist over the water.",
});

await client.Statuses.PostAsync(new PostStatusParameters {
    Text = "Morning at the harbor.",
    MediaIds = [media.Id],
});
```

`MediaUploadOptions` reports the bytes sent and bounds the processing wait. With
`MastodonClientOptions.RequireMediaDescriptions` on, an upload without a description is refused
before anything is sent.

### Streaming

A streaming connection reconnects by itself, with backoff, and tells you in order with the
other events when it was disconnected and when it is back. What it missed meanwhile is yours to
fetch, since only you know which views need it: `Pagination.FetchNewerAsync` gets everything
newer than the newest post a view shows, oldest first.

```csharp
using Oire.MastoSharp.Streaming;

var newestId = page.Items[0].Id; // the newest post the home view shows

await using var connection = await client.Streaming.ConnectAsync(
    new StreamingOptions { Instance = server.Instance });
await connection.SubscribeAsync(StreamName.User);

await foreach (var streamEvent in connection.ReadEventsAsync(cancellationToken)) {
    switch (streamEvent) {
        case StatusEvent { Status: var status }:
            ShowNewPost(status);
            newestId = status.Id;
            break;
        case DeleteEvent { StatusId: var deletedId }:
            RemovePost(deletedId);
            break;
        case NotificationEvent { Notification: var notification }:
            ShowNotification(notification);
            break;
        case DisconnectedEvent { RetryIn: var retryIn }:
            ShowOffline(retryIn);
            break;
        case ConnectedEvent { IsReconnect: true } or EventsDroppedEvent:
            var missed = await Pagination.FetchNewerAsync(
                (paging, token) => client.Timelines.GetHomeAsync(paging: paging, cancellationToken: token),
                newestId, maxItems: 200, cancellationToken);

            foreach (var status in missed.Items) {
                ShowNewPost(status);
            }

            if (missed.Items.Count > 0) {
                newestId = missed.Items[^1].Id;
            }

            // missed.Complete is false when more than 200 were missed: reload the view instead.
            break;
    }
}
```

`EventsDroppedEvent` comes when your code reads more slowly than the server sends and the
buffer (`StreamingOptions.BufferSize`) overflows. A token the server refuses ends the
enumeration with a `MastodonUnauthorizedException`. For your own tests,
`InMemoryStreamingTransport` (`StreamingOptions.Transport`) feeds a connection the events you
build.

### Errors and rate limits

Every failure is a `MastodonException`. A response with an error status has its own type, with
the server's `Error` and `ErrorDescription`; a connection failure or a timeout is a
`MastodonConnectionException`. Only your own cancellation stays an
`OperationCanceledException`.

```csharp
try {
    await client.Statuses.PostAsync(new PostStatusParameters { Text = text });
} catch (MastodonValidationException exception) {
    // 422: exception.Details["text"][0].Error is "ERR_TOO_LONG".
} catch (MastodonRateLimitException exception) {
    // 429: try again after exception.RetryAfter.
} catch (MastodonUnauthorizedException) {
    // 401: the token was revoked; sign in again.
} catch (MastodonException exception) when (exception.IsTransient) {
    // No connection, a timeout or a server error: try again later.
}
```

The rate-limit headers of the latest response are in `client.LastRateLimit`:

```csharp
if (client.LastRateLimit is { } rateLimit) {
    Console.WriteLine($"{rateLimit.Remaining} of {rateLimit.Limit} left until {rateLimit.ResetsAt}");
}
```

### Notifications, plain and grouped

The library covers both of Mastodon's notification APIs. Grouped notifications
(`client.GroupedNotifications`) exist only on Mastodon 4.3 and later and on Pleroma 2.11 and
later; GoToSocial, Akkoma, older Pleroma and the other servers have only the plain list
(`client.Notifications`). Where grouped notifications exist, read your notifications view
grouped, and use the plain list where you want single notifications, such as a mentions view;
on other servers, use the plain list throughout.
`ServerFeatures.Get(server, ServerFeature.GroupedNotifications)` tells you which applies.
Streaming delivers plain notifications on every server.

### Blocks and mutes

`client.Blocks`, `client.Mutes` and `client.DomainBlocks` list the accounts and servers the user
blocks or mutes, a page at a time; blocking or muting one account is `client.Accounts.BlockAsync`
or `MuteAsync`. Nothing lists who blocks or mutes the user, because no server exposes it: ask
about one account at a time with `client.Accounts.GetRelationshipsAsync`, whose
`Relationship.BlockedBy` says whether that account blocks the user.

## License

Apache License 2.0. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
