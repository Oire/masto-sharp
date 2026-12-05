# Changelog

All notable changes to MastoSharp are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this
project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0
onward the public API is stable: additions come in a minor release and breaking changes only
in a major one.

## [Unreleased]

## [1.0.0] - 2026-12-05

The first release: a Mastodon API client for .NET 10 covering the whole client API of
Mastodon 5.0, the servers that implement it, and the extensions they add. Every entry below is
new.

### Added

#### The client

- `MastodonClient`: one account (or none, for anonymous calls) on one server, safe to share
  between threads, over the caller's `HttpClient` or one the library shares process-wide. The
  token goes only in each request's `Authorization` header, never in a log, an exception message
  or a `ToString()`.
- `MastodonClientOptions`: the `HttpClient`, the `User-Agent` (`MastoSharpInfo.UserAgent` by
  default), `RequestTimeout` and `UploadTimeout`, `RequireMediaDescriptions`, a `TimeProvider`,
  an `ILoggerFactory`, and the `Server`, which `MastodonClient.GetServerAsync` otherwise detects
  once and keeps. A request that differs between servers falls back to Mastodon's form when
  the server cannot be detected.
- Typed errors, each with the server's `Error` and `ErrorDescription` and the rate limit:
  `MastodonBadRequestException` (400), `MastodonUnauthorizedException` (401),
  `MastodonForbiddenException` (403), `MastodonNotFoundException` (404, and 410, which
  GoToSocial answers for a deleted post), `MastodonConflictException` (409),
  `MastodonValidationException` (422, with each field's details, nested error objects
  included), `MastodonRateLimitException` (429, with `RetryAfter` from `Retry-After` or the
  rate-limit reset), `MastodonServerException` (5xx), `MastodonConnectionException` (no
  response, or a timeout, a body cut off included) and `MastodonResponseException` (a body that
  does not parse, with its start in `BodyExcerpt`, left empty for a token, a new account's token
  or an app registration, which carry secrets), with `IsTransient` for a retry policy. Only the caller's own cancellation stays an
  `OperationCanceledException`.
- The latest rate-limit headers in `MastodonClient.LastRateLimit` (`RateLimitStatus`).
- Paging: `Paging`, `Page<T>` with `Next` and `Previous` from the `Link` header (opaque IDs
  included), `Pagination.FetchNewerAsync` to fill a gap after a known ID, oldest first, saying
  when it stopped early (`GapFill<T>`), `Pagination.EnumerateAsync`, and `MastodonId.Compare` to
  order IDs of any server's format.

#### Models and JSON

- The entities in `Oire.MastoSharp.Models`, as Mastodon 5.0 documents them, with the other
  servers' fields a client can use. Public models are records with `init` accessors;
  collections are `IReadOnlyList<T>` and a missing or `null` one reads as empty.
- Open enums (`StatusVisibility`, `NotificationType`, `MediaType`, `QuoteState`,
  `StatusContentType` and the rest) keep values the library does not know and round-trip them.
- Times read from full timestamps, dates alone and Unix seconds (one outside the range of a time
  is a `JsonException`, so a `MastodonResponseException`, like any value that cannot be read); IDs
  sent as numbers read as strings.
- `MastodonJsonContext`, the public source-generated JSON context, through which every model
  round-trips without reflection, for a cache say.

#### Sign-in and sign-up

- `MastodonAuthorization` in `Oire.MastoSharp.Auth`: registers an app, reads the server's OAuth
  metadata, builds the authorization address with PKCE (and Mastodon 5.0's `OAuthPrompt.Create`
  and invite code for signing up), exchanges the code, reads a pasted code or address with
  `ParseCode`, gets an app token, revokes tokens, and verifies an app and the OpenID Connect
  user information. An `http` endpoint in an `https` server's metadata is used over `https`, so
  the client secret, the code and the PKCE verifier never go over plain HTTP.
- `LoopbackRedirectListener`: receives the redirect on `127.0.0.1`, checks its state (a redirect
  with another state or none, from a stale tab say, is refused and the wait goes on), and shows
  a page the caller can replace. `AuthorizationParameters` asks for the sign-up form, an invite
  code, a forced sign-in and the page's language. `OAuthScopes` names every scope.
- `Accounts.RegisterAsync`: registering an account with an app token, deprecated by Mastodon 5.0
  in favor of signing up through OAuth, and still the way on other servers.

#### Servers and features

- `ServerDetector` in `Oire.MastoSharp.Servers`: from a domain, an address or a handle, follows
  NodeInfo, host-meta and WebFinger to the host that serves the API (split-domain servers
  included) and returns a `ServerInfo`: the `ServerSoftware` (Mastodon with glitch-soc and
  Hometown, Fedibird, GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET, Sharkey,
  Firefish, Pixelfed, Hollo, snac, Takahē, or any other name as reported), its `ServerVersion`
  (prereleases, build labels and git-describe builds included), Mastodon's API version, the
  account domain (GoToSocial's `account_domain`, read into `Instance.AccountDomain`, where its
  `domain` is its host), the instance document and the post formats it accepts. An `https`
  address never leads to a plain-HTTP request, NodeInfo document or API host, whatever the
  discovered links say. A server
  without Mastodon's API, such as Misskey, is a `MastodonApiNotSupportedException` naming it; an
  API that fails for now (a timeout, a server error, a rate limit) keeps its own exception, to
  retry, even when a split-domain server's other host answers 404.
- `ServerFeatures`: Supported, Unsupported or Unknown for each `ServerFeature`, from Mastodon's
  version and API version, and for GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET,
  Sharkey, Pixelfed, Fedibird, glitch-soc and Hometown from tables written from their own
  documentation, changelogs and source. Every gated member names its `ServerFeature`.

#### Reading

- `Timelines`: home (with Mastodon 5.0's filters), public (also anonymously, on any server that
  allows it), hashtag, list, trending link, favorites and bookmarks.
- `Statuses`: a status or several, its thread (`StatusContext`, with Mastodon 4.5's
  `AsyncRefresh`), its edits and source, its translation, who boosted or favorited it, and the
  statuses that quote it. `Polls`: reading and voting.
- `Accounts`: an account by ID, by handle or by search, several at once, its posts, followers
  and follows, featured accounts and hashtags, the user's relationships with accounts, familiar
  followers, and the lists that hold an account.
- `Search`, `Trends`, `Directory` and `Suggestions`; `Instance`: the instance document (v2, with
  v1 as it is), custom emoji, rules, published domain blocks, the extended description, the
  privacy policy and terms of service, languages, peers, activity, oEmbed and the health check.

#### Posting

- `Statuses.PostAsync` and `ScheduleAsync` (`PostStatusParameters`: text, media, a poll, a
  reply, a content warning, visibility, language, a quote and its policy, and Markdown or HTML
  where the server accepts it; a quote needs no text), with an `Idempotency-Key` a retry can
  repeat; editing (an edit with no text, media or poll is left to the server, since a quote keeps
  its quote), deleting (with Mastodon 4.4's `deleteMedia`), boosting, favoriting, bookmarking,
  pinning and muting a conversation, and their undoing; revoking a quote and setting a quote
  policy.
- `Media`: uploading through `/api/v2/media` (`MediaUpload`, with a description, focal point and
  thumbnail), waiting while the server processes it (`MediaUploadOptions`, ending in a
  `MediaProcessingTimeoutException`, which a poll still waiting for its answer cannot outlast),
  reporting the bytes sent, and reading, describing and deleting an upload.
  `RequireMediaDescriptions` refuses an upload without a description before anything is sent.
- `ScheduledStatuses`: listing, reading, rescheduling and canceling.

#### Notifications

- `Notifications`: the plain list on every server, filtered by type or account, with Mastodon
  4.6's fallback for unsupported types; one notification, dismissing one or all, the unread
  count; the notification policy and the filtered notification requests.
- `GroupedNotifications`: Mastodon 4.3's and Pleroma 2.11's grouped notifications, with the
  accounts and posts they refer to, a group, its accounts, dismissing it, and the unread count.
- `Conversations` and `Markers` (a conflicting save is a `MastodonConflictException`).

#### Streaming

- `Streaming.ConnectAsync` in `Oire.MastoSharp.Streaming`: a `StreamingConnection` to the user,
  public, hashtag, list and direct streams, multiplexed on one socket where the server allows
  it, that reconnects with jittered backoff and says so in order with the other events
  (`DisconnectedEvent`, then `ConnectedEvent` with `IsReconnect`), detects a dead socket, reports
  dropped events (`EventsDroppedEvent`) and stops for good on a refused token. Every event type
  has a public constructor, and `InMemoryStreamingTransport` feeds a connection in an
  application's tests. `StreamingOptions.ConfigureWebSocket` sets up each socket (a proxy, a
  client certificate, a private root). A token the `Sec-WebSocket-Protocol` header cannot carry
  is refused by `ConnectAsync` without being repeated (or sent in the query with
  `TokenInQuery`), and a setting no socket can open with ends the connection instead of retrying.
  An `https` client always streams over `wss`, even when the instance gives a `ws` address.
  On the shared socket, subscribe and unsubscribe messages reach the server in the order the
  subscriptions changed, even from several threads; a subscribe or unsubscribe canceled before
  its message is sent is undone, and a message that cannot be sent drops the socket, whose
  reconnect sends every subscription again.

#### The user's account

- `Accounts`: following (with reblogs, notifications and languages), unfollowing, removing a
  follower, blocking, muting (for a duration), featuring an account, private notes, the
  user's credentials (`VerifyCredentialsAsync`, with Mastodon 5.0's `AccountState`) and their
  update (`UpdateCredentialsAsync`, JSON or multipart), and the user's preferences.
- `Profile`: Mastodon 4.6's profile, and removing the avatar or header.
- `Lists`, `Filters` (v2) and `LegacyFilters` (v1), `FollowRequests`, `Blocks`, `Mutes`,
  `DomainBlocks`, `Reports`, `Tags` (following and featuring) and `FeaturedTags`.
- `Collections` (Mastodon 4.6): creating, reading, changing and deleting collections of
  recommended accounts, adding and removing accounts, and withdrawing from another user's.
- `Announcements` (with Mastodon 5.0's `ReactionsAllowed`) and `AnnualReports`.

#### Web Push

- `Push`: the token's Web Push subscription, subscribed, read, changed and removed, with RFC
  8291's encoding on Mastodon 4.4. In `Oire.MastoSharp.Push`, `WebPushKeys` makes, exports and
  imports the receiver's keys, and `WebPushDecryptor` decrypts a push in either encoding into a
  `PushNotification`.

#### The admin API

- `Admin`, in `Oire.MastoSharp.Admin`: accounts (v2 and v1 lists, approving, rejecting, acting
  against and restoring), reports, domain blocks and allows, e-mail domain blocks, IP blocks,
  canonical e-mail blocks, trends and link publishers, hashtags, the dashboard's dimensions,
  measures and retention, and Mastodon 5.0's server checks.

#### The other servers' extensions

- In `Oire.MastoSharp.Extensions`: emoji reactions on posts (`Status.EmojiReactions` from each
  server's field, and `Reactions` on each server's paths: Akkoma, Pleroma and Mitra's,
  Fedibird's, and Iceshrimp.NET's, Sharkey's and Firefish's); Pleroma's chats (`Chats`, with
  their notification and stream event); GoToSocial's interaction policies
  (`InteractionPolicies`, `InteractionRequests`, `Status.InteractionPolicy`).
- Akkoma's bubble timeline; local-only posts (glitch-soc, Hometown, GoToSocial, Akkoma and
  Pleroma) and expiring posts (Akkoma, Pleroma and Fedibird); quotes posted with the field each
  server takes (`quote_id` on Mitra, Fedibird, Friendica, Sharkey, Firefish, and Pleroma before
  2.10.0 and Akkoma before 3.18.0) and read from each server's shape; and the fields of Akkoma's
  and Pleroma's `pleroma` objects.
- Sharkey's single-notification path (Firefish's too), and Sharkey's version read from an instance document that says
  `like Akkoma`.

#### Documentation and samples

- `README.md`'s usage guide, every example of which a test runs; `docs/coverage.md`, every
  Mastodon method and entity with the member that covers it; `TESTING.md` for the live suite
  against GoToSocial and Mastodon in Docker.
- The console sample (`samples/MastoSharp.Samples.Cli`): detects a server, signs in, reads the
  home timeline and a thread, and streams; it publishes under NativeAOT with no trimming warning.

[Unreleased]: https://github.com/Oire/masto-sharp/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/Oire/masto-sharp/releases/tag/v1.0.0
