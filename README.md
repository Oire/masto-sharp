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

Usage examples arrive with the client itself: detecting a server, signing in, reading a
timeline, posting and streaming.

### Notifications, plain and grouped

The library covers both of Mastodon's notification APIs. Grouped notifications
(`client.GroupedNotifications`) exist only on Mastodon 4.3 and later; GoToSocial, Akkoma,
Pleroma and the other servers have only the plain list (`client.Notifications`). On Mastodon
4.3 and later, read your notifications view grouped, and use the plain list where you want
single notifications, such as a mentions view; on other servers, use the plain list throughout.
`ServerFeatures.Get(server, ServerFeature.GroupedNotifications)` tells you which applies.
Streaming delivers plain notifications on every server.

## License

Apache License 2.0. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
