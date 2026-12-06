# MastoSharp

A Mastodon API client for .NET, written for what a full-featured client needs. It covers the
whole client API: sign-in and sign-up through OAuth, every timeline, notifications (plain and
grouped), posting with media, polls and quotes, threads, collections, announcements, streaming
with reconnection, the account, list and filter management around them, Web Push subscriptions
and the moderation (admin) API.

[![Build](https://github.com/Oire/masto-sharp/actions/workflows/dotnet.yml/badge.svg?branch=master)](https://github.com/Oire/masto-sharp/actions/workflows/dotnet.yml)
[![NuGet](https://img.shields.io/nuget/v/Oire.MastoSharp?logo=nuget&label=NuGet)](https://www.nuget.org/packages/Oire.MastoSharp)
[![License: Apache 2.0](https://img.shields.io/badge/license-Apache%202.0-blue)](https://github.com/Oire/masto-sharp/blob/master/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download)

It works with Mastodon and its forks (glitch-soc, Hometown, Fedibird) and with the servers that
implement Mastodon's client API (GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET,
Sharkey, Pixelfed and others), covers the extensions those servers add, and tells you which
server you are talking to, so your application can offer only what that server supports.

The library has no user interface and no user-facing text. It is built on `HttpClient` and
`ClientWebSocket`, every model is source-generated System.Text.Json, every call is async and
takes a `CancellationToken`, a client is safe to share between threads, and the package is
trimming- and NativeAOT-compatible.

## Status

1.0.0 is released on nuget.org, and the public API is stable: additions come in a minor
version, and breaking changes only in a major one. [CHANGELOG.md](CHANGELOG.md) lists what each
release changed.

## Install

```
dotnet add package Oire.MastoSharp
```

Targets .NET 10.

## What it covers

Every method and entity of Mastodon's client API as of Mastodon 5.0, each listed with the C#
member that covers it in [docs/coverage.md](docs/coverage.md), which also names the few
endpoints left out and why. A `MastodonClient` holds one API group per property:

- Reading: `Timelines` (home, public, hashtag, list, link, favorites, bookmarks), `Statuses`
  (threads, edits and their history, translation, quotes), `Polls`, `Search`, `Trends`,
  `Directory`, `Suggestions`, `Instance` (the instance document, custom emoji, rules, policies).
- Posting: `Statuses` (posting, scheduling, editing, deleting, boosting, favoriting,
  bookmarking, pinning), `Media` (upload with processing), `ScheduledStatuses`.
- Notifications: `Notifications` (the plain list, the notification policy and filtered
  requests) and `GroupedNotifications`; `Conversations` and `Markers`.
- The account: `Accounts` (accounts, relationships, following, blocking and muting, sign-up),
  `Profile`, `Lists`, `Filters` and `LegacyFilters`, `FollowRequests`, `Blocks`, `Mutes`,
  `DomainBlocks`, `Reports`, `Tags`, `FeaturedTags`, `Collections`, `Announcements`,
  `AnnualReports`.
- `Streaming` (WebSockets, with reconnection) and `Push` (Web Push subscriptions; decryption in
  `Oire.MastoSharp.Push`).
- `Admin`: the moderation API, in `Oire.MastoSharp.Admin`.
- The other servers' extensions, in `Oire.MastoSharp.Extensions`: `Reactions`, `Chats`,
  `InteractionPolicies` and `InteractionRequests`.

Outside the client, `MastodonAuthorization` signs in and `ServerDetector` finds the server, since
both come before there is a token.

## Usage

Every call is async and takes an optional `CancellationToken`, last. The examples below leave
it out. A runnable console sample that detects a server, signs in, reads the home timeline and
a thread, and streams is in [samples/MastoSharp.Samples.Cli](samples/README.md).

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

The detected software is one of Mastodon (glitch-soc and Hometown included), Fedibird,
GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET, Sharkey, Firefish, Pixelfed, Hollo,
snac and Takahē, or any other name, kept as the server reports it. A split-domain server, whose
accounts are `@alice@example.com` while its API is at `social.example.com`, is found from either.

`ServerFeatures` answers whether that server supports a feature: `Supported`, `Unsupported`, or
`Unknown` for a server the library knows too little about, where trying the call and handling
the error is the way to find out. Mastodon is answered from its version and API version, the
other servers from tables written from their own documentation and changelogs. Every member a
server may lack names its `ServerFeature` in its documentation.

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

To let the user create an account instead (Mastodon 5.0, `ServerFeature.OAuthSignUp`), ask the
authorization page for its sign-up form; the code comes back and is exchanged as for a sign-in.
On other servers, `client.Accounts.RegisterAsync` with an app token is still the way. To sign
out, revoke the token:

```csharp
var signUp = MastodonAuthorization.CreateAuthorizationRequest(
    server.ApiBaseUri, app, listener.RedirectUri, scopes, metadata,
    new AuthorizationParameters { Prompt = OAuthPrompt.Create, InviteCode = inviteCode });

// Later, to sign out:
await authorization.RevokeTokenAsync(server.ApiBaseUri, app, token.AccessToken);
```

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
pass them back as they are, since some lists page by IDs of their own.
`Pagination.EnumerateAsync` walks every page of a list for you, following `Next`. A post's
content is HTML. A boost is a status whose `Reblog` is the boosted post.

A thread is a post's context: the posts it replies to, oldest first, and the replies to it.

```csharp
var context = await client.Statuses.GetContextAsync("113598100000000001");

Console.WriteLine(context.Ancestors.Count);   // 1
Console.WriteLine(context.Descendants.Count); // 2
```

### Another server's timeline

A client without a token makes anonymous calls, which is how to read another server's public
timeline where that server lets visitors read it:

```csharp
using Oire.MastoSharp.Api;

var other = new MastodonClient(new Uri("https://other.example.org"), accessToken: null);
var local = await other.Timelines.GetPublicAsync(new PublicTimelineParameters { Local = true });

Console.WriteLine(local.Items.Count); // 2
```

A server that keeps its timelines to signed-in users answers with an error, a
`MastodonUnauthorizedException` or a `MastodonValidationException` depending on the server.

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
before anything is sent, and so is clearing one: a safety net for an application that asks for
descriptions in its own interface, so that none slips through.

### Post formats

Plain text is every server's format. Some servers also take Markdown, HTML or BBCode, which the
detected `ServerInfo.PostFormats` lists (an administrator can turn them off, so the list comes
from the server, not from its software):

```csharp
if (server.PostFormats.Contains(StatusContentType.Markdown)) {
    await client.Statuses.PostAsync(new PostStatusParameters {
        Text = "The night train was *forty minutes* late again.",
        ContentType = StatusContentType.Markdown,
    });
}
```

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

### Errors, timeouts and rate limits

Every failure of a request is a `MastodonException`. A response with an error status has its own type, with
the server's `Error` and `ErrorDescription`: 400, 401, 403, 404 (and 410, which GoToSocial
answers for a deleted post), 409, 422 (with each field's details), 429 and server errors. A
connection failure or a timeout is a `MastodonConnectionException`. Only your own cancellation
stays an `OperationCanceledException`. The library never retries and never waits out a rate
limit: your retry policy decides, from `IsTransient` and `RetryAfter`.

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

Each request may take `MastodonClientOptions.RequestTimeout` (30 seconds by default), and each
upload `UploadTimeout` (10 minutes). Without an `HttpClient` of yours, every client shares one
the library creates; if you pass your own, set its `Timeout` to `Timeout.InfiniteTimeSpan`, since
the library applies its own timeouts and the default 100 seconds would cut a long upload short,
and give its handler `AutomaticDecompression = DecompressionMethods.All`. Streaming opens its own
WebSocket and does not use that `HttpClient`: set the same proxy, client certificate or
certificate check for it with `StreamingOptions.ConfigureWebSocket`, which is called before
every connect, reconnects included.

Pass an `ILoggerFactory` as `MastodonClientOptions.LoggerFactory` to log each request and its
outcome; an access token, a client secret, a PKCE verifier or an authorization code never
appears in a log message.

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

### The other servers' extensions

What other servers add to Mastodon's API is covered where a client can use it, each gated by its
`ServerFeature`:

- emoji reactions on posts (`Status.EmojiReactions`, and `client.Reactions` to react, unreact
  and list who reacted), on Akkoma, Pleroma, Mitra, Fedibird, Iceshrimp.NET, Sharkey and
  Firefish, each on its own paths;
- Pleroma's chats (`client.Chats`) and Akkoma's bubble timeline
  (`Timelines.GetBubbleAsync`);
- local-only posts (`PostStatusParameters.LocalOnly`, or `StatusVisibility.Local` on Akkoma and
  Pleroma; `Status.LocalOnly` reads both) and expiring posts (`PostStatusParameters.ExpiresIn`);
- quotes on the servers that had them before Mastodon, posted with the field each server takes
  and read from each server's shape into `Status.Quote`;
- GoToSocial's interaction policies (`Status.InteractionPolicy`, `client.InteractionPolicies`
  and `client.InteractionRequests`);
- the post formats above, and the fields of Akkoma's and Pleroma's `pleroma` objects a client
  can use (`Status.PlainTextContent`, `Account.IsAdmin` and others).

The library sends a request the way the client's server takes it (the quote field, the
reaction paths, Sharkey's single-notification path), so it asks which server that is: pass the
detected `ServerInfo` as `MastodonClientOptions.Server`, or the client detects it on the first
call that needs it.

Emoji reactions have no Mastodon form: on a server without a reaction API the library knows
(Mastodon itself included), `client.Reactions` throws `NotSupportedException` before sending
anything. Check `ServerFeatures.Get(server, ServerFeature.EmojiReactions)` first.

### Web Push

`WebPushKeys` makes the keys a push subscription needs; keep `keys.Export()` with the account,
in the system's credential store. Subscribe with the address your push service gave you:

```csharp
using Oire.MastoSharp.Push;

var keys = WebPushKeys.Create();

var subscription = await client.Push.SubscribeAsync(new PushSubscriptionParameters {
    Endpoint = endpoint,
    P256dh = keys.PublicKey,
    Auth = keys.AuthSecret,
    Standard = true,
    Alerts = new PushAlerts { Mention = true, Follow = true },
});

Console.WriteLine(subscription.Alerts.Mention); // True
```

When a push reaches your endpoint, `WebPushDecryptor.Decrypt(keys, body, …)` takes its body and
its encryption headers and returns a `PushNotification`: the notification's ID and type, and a
title and text ready to show. `Standard` asks for RFC 8291's encoding (Mastodon 4.4,
`ServerFeature.StandardWebPush`); the decryptor reads that and the older one alike.

### The admin API

Moderators reach the admin API through `client.Admin`, with a token that has the `admin:read`
and `admin:write` scopes it needs (`OAuthScopes` names each):

```csharp
using Oire.MastoSharp.Admin;

var pending = await client.Admin.Accounts.GetAsync(
    new AdminAccountParameters { Status = AdminAccountStatus.Pending });

foreach (var account in pending.Items) {
    await client.Admin.Accounts.ApproveAsync(account.Id);
}
```

It covers accounts, reports, domain blocks and allows, e-mail domain and canonical e-mail
blocks, IP blocks, trends, hashtags, the dashboard's metrics, and Mastodon 5.0's server checks.

### Blocks and mutes

`client.Blocks`, `client.Mutes` and `client.DomainBlocks` list the accounts and servers the user
blocks or mutes, a page at a time; blocking or muting one account is `client.Accounts.BlockAsync`
or `MuteAsync`. Nothing lists who blocks or mutes the user, because no server exposes it: ask
about one account at a time with `client.Accounts.GetRelationshipsAsync`, whose
`Relationship.BlockedBy` says whether that account blocks the user.

### Names and spelling

C# names are American English and PascalCase (`FavoriteAsync`, `Status.Favorited`), and
otherwise keep Mastodon's own terms (`Status`, `Reblog` for a boost), so they are easy to find
next to Mastodon's documentation. Mastodon's paths, JSON names and notification type spell
favorite the British way, and the library sends that spelling unchanged, since a server
understands no other. Mastodon 5.0's interface calls favorites "likes", bookmarks "saved posts"
and lists "custom feeds", but its API keeps the old names, and so does the library. A few types
are named apart from common .NET names: `MastodonList`, `StatusContext`, `StatusApplication`,
`OAuthToken`.

## What is not covered

- Misskey's own API, which is not Mastodon's: a Misskey server without a Mastodon-compatible
  layer is detected and reported as unsupported. Sharkey's and Iceshrimp.NET's Mastodon layers
  are covered like any other server's.
- Server-to-server ActivityPub: signing requests, fetching actors and objects directly.
- Endpoints Mastodon removed or replaced (each listed in [docs/coverage.md](docs/coverage.md)
  with its reason), and the web interface's own routes.
- Two changes Mastodon makes only for a JSON `null`, which the library never sends: removing a
  collection's hashtag, and making an expiring IP block permanent (delete it and create it again).

## Contributing

Issues and pull requests are welcome. A few rules keep the library as it is:

- One type per file, named after it, and no nested types; `SourceLayoutTests` checks it.
- Every public member has a doc comment and its line in `src/MastoSharp/PublicAPI.Unshipped.txt`;
  the build fails otherwise.
- Test fixtures are JSON written by hand from the API documentation, with invented content
  (`alice` and `bob` at `example.com`), never copied from the documentation or from real posts.
- Every example in this README has its test in `tests/MastoSharp.Tests/ReadmeExampleTests.cs`.
- A live suite runs against GoToSocial and Mastodon in Docker; [TESTING.md](TESTING.md) says how
  to run it.

[CLAUDE.md](CLAUDE.md) has the full conventions and the commands CI runs.

## License

Apache License 2.0. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
