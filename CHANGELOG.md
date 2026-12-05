# Changelog

All notable changes to MastoSharp are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this
project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0
onward the public API is stable: additions come in a minor release and breaking changes only
in a major one.

## [Unreleased]

### Added

- `MastoSharpInfo`: the library's version, and the default `User-Agent` product token it sends
  to servers (`Oire.MastoSharp/<version>`).
- `MastodonClient` and `MastodonClientOptions`: a thread-safe client for one server and one
  account (or anonymous), over the caller's `HttpClient` or one shared process-wide, with the
  token sent only in each request's `Authorization` header, a per-request timeout, and the
  latest rate-limit headers in `LastRateLimit`.
- Typed errors: `MastodonBadRequestException` (400), `MastodonUnauthorizedException` (401),
  `MastodonForbiddenException` (403), `MastodonNotFoundException` (404),
  `MastodonConflictException` (409), `MastodonValidationException` (422, with each field's
  details), `MastodonRateLimitException` (429, with `RetryAfter`), `MastodonServerException`
  (5xx), `MastodonConnectionException` (no response, or a timeout) and
  `MastodonResponseException` (a body that does not parse), with `IsTransient` for a retry
  policy.
- Paging: `Paging`, `Page<T>` (its `Next` and `Previous` read from the `Link` header),
  `Pagination.FetchNewerAsync` to fill a gap after a known ID, `Pagination.EnumerateAsync`, and
  `MastodonId.Compare` to order IDs of any server's format.
- `MastodonJsonContext`, the public source-generated JSON context, and `ServerFeature` and
  `FeatureSupport`, which the documentation of gated members names.
- The core models in `Oire.MastoSharp.Models`: `Status` (reblogs, polls, media, preview cards,
  quotes in both of Mastodon's forms, the quote policy and filter matches), `Account` and their
  parts, with open enums (`StatusVisibility`, `MediaType`, `QuoteState`, `QuoteApprovalPolicy`,
  `FilterContext`, `FilterAction`, `PreviewCardType`, `ApprovalAudience`, `ApprovalOutcome`)
  that keep values the library does not know. Missing or `null` collections read as empty, and
  times read from full timestamps, dates alone and Unix seconds.
- Sign-in and sign-up in `Oire.MastoSharp.Auth`: `MastodonAuthorization` registers an app,
  reads the server's OAuth metadata, builds the authorization address with a PKCE challenge
  (and, on Mastodon 5.0, `OAuthPrompt.Create` and an invite code for signing up), exchanges the
  code, reads a pasted code with `ParseCode`, gets an app token, revokes tokens, and verifies an
  app token and the OpenID Connect user information. `LoopbackRedirectListener` receives the
  redirect on `127.0.0.1` with a page the caller can replace. `OAuthScopes` names every scope.
  Secrets never appear in logs, exception messages or `ToString()`.
- `MastodonClient.Accounts.VerifyCredentialsAsync`: the signed-in user's `CredentialAccount`,
  with its `AccountSource`, its `Role` and, on Mastodon 5.0, its `AccountState`
  (`allowNonfunctional` returns an account still waiting for confirmation or approval).
- Server detection in `Oire.MastoSharp.Servers`: `ServerDetector.DetectAsync` takes a domain,
  an address or a handle, follows NodeInfo, host-meta and WebFinger to the host that serves the
  API (split-domain servers included), and returns a `ServerInfo`: the `ServerSoftware` (Mastodon
  with glitch-soc and Hometown, Fedibird, GoToSocial, Akkoma, Pleroma, Friendica, Mitra,
  Iceshrimp.NET, Sharkey, Firefish, Pixelfed, Hollo, snac, Takahē, and any other name as
  reported), its parsed `ServerVersion` (prereleases, build labels and git-describe builds
  included), Mastodon's API version, the account domain, the instance document and the post
  formats it accepts (`StatusContentType`). A server without Mastodon's API, such as Misskey, is
  a `MastodonApiNotSupportedException` naming it. `ServerFeatures.Get` answers each
  `ServerFeature` for a server as Supported, Unsupported or Unknown.
- `MastodonClientOptions.Server` and `MastodonClient.GetServerAsync`: the server a client talks
  to, given or detected once and kept.
- `MastodonClient.Instance`: the instance document (v2, falling back to v1), the older document
  as it is, custom emoji, rules, the published domain blocks, the extended description, the
  privacy policy, the terms of service (current or from a given day), the translation and
  server languages, peers, weekly activity, a post's oEmbed preview, and the health check.
- `MastodonClient.Timelines`: the home timeline (with Mastodon 5.0's filters in
  `HomeTimelineParameters`), the public timeline (also anonymously, on any server), a hashtag's
  (with more tags to match any, all or none of), a list's, a trending link's, and the user's
  favorites and bookmarks, each a `Page<Status>` with the paging of the pages beside it.
- `MastodonClient.Accounts.GetStatusesAsync`: an account's posts, with media only, without
  replies, reblogs or private mentions, pinned only, or with a given hashtag
  (`AccountStatusesParameters`).
- `MastodonClient.Notifications`: the user's notifications one by one, on every server, filtered
  by type or account, with Mastodon 4.3's filtered notifications and 4.6's fallback text for
  types a client does not support; a single notification, dismissing one or all, and the unread
  count. `MastodonClient.GroupedNotifications`: Mastodon 4.3's grouped notifications, with the
  accounts (in full or, with `ExpandAccounts.PartialAvatars`, in part) and posts they refer to and
  `FindAccount`, `FindPartialAccount` and `FindStatus` to resolve them; a group, its accounts,
  dismissing it, and the unread count. `Notification` carries its `Report`, its severed
  relationships (`RelationshipSeveranceEvent`), its moderation warning (`AccountWarning`, with
  the user's `Appeal`) and its `NotificationFallback`; `NotificationType` knows every Mastodon
  type and the emoji reactions of Akkoma and Pleroma (`PleromaEmojiReaction`) and of Fedibird and
  other forks (`EmojiReaction`), whose `Emoji` and `EmojiUrl` it reads.
- `MastodonClient.Statuses`: a status, several at once (Mastodon 4.3), posting
  (`PostStatusParameters`: text, media, a poll with `PollParameters`, a reply, a content
  warning, visibility, language, a quote and its policy on Mastodon 4.5, and Markdown or HTML
  through `ContentType` where the server accepts it), with an `Idempotency-Key` that a retry can
  repeat; scheduling (`ScheduleAsync`, returning a `ScheduledStatus`); deleting, with its source
  for "delete and redraft" and Mastodon 4.4's `deleteMedia`; reblogging (with a visibility),
  favoriting and bookmarking and their undoing; who reblogged or favorited a status; and a
  status's thread (`StatusContext`), with Mastodon 4.5's `AsyncRefresh` for remote replies still
  being fetched, and `GetAsyncRefreshAsync` to ask where it stands.
- `MastodonClient.Media`: uploading an image, a video, an animation or an audio track
  (`MediaUpload`, with its description, focal point and a custom thumbnail as a `FileUpload`),
  waiting while the server processes it (`MediaUploadOptions`: poll intervals, a processing
  timeout that ends in a `MediaProcessingTimeoutException` with the media's ID, or no waiting at
  all) and reporting the bytes sent through an `IProgress<long>`; reading, describing and (on
  Mastodon 4.4) deleting an upload not yet attached to a status. The caller's streams are never
  disposed. `MastodonClientOptions.RequireMediaDescriptions` refuses an upload without a
  description, or clearing one, before anything is sent.
- `OAuthScopes.ReadFavorites` and `OAuthScopes.WriteFavorites`.
- Streaming in `Oire.MastoSharp.Streaming`: `MastodonClient.Streaming.ConnectAsync` opens a
  `StreamingConnection` that subscribes to the user's, the public, a hashtag's, a list's and the
  direct streams (`StreamName`), on one socket where the server allows it and one per stream
  where it does not (`MultiplexMode`), with the token in the WebSocket subprotocol or, with
  `StreamingOptions.TokenInQuery`, in the query. `ReadEventsAsync` yields `StatusEvent`,
  `StatusEditEvent`, `DeleteEvent`, `NotificationEvent`, `ConversationEvent` (with the new
  `Conversation` model), `FiltersChangedEvent`, `NotificationsMergedEvent`, `StreamErrorEvent`
  and, for anything else, `UnknownStreamEvent`. The connection reconnects with a growing,
  jittered delay, telling the reader in order with the other events (`DisconnectedEvent`, then
  `ConnectedEvent` with `IsReconnect`), detects a dead socket through WebSocket keep-alive, drops
  the oldest events when the reader falls behind and says how many (`EventsDroppedEvent`), and
  ends with a `MastodonUnauthorizedException` when the server refuses the token.
  `InMemoryStreamingTransport` feeds a connection in an application's own tests, and every event
  type has a public constructor. `Streaming.IsHealthyAsync` asks the streaming server's health
  check. `StreamingOptions.ConfigureWebSocket` sets up each socket before it connects, a
  reconnect included (a proxy, a client certificate, a certificate check for a private root).
- The usage guide in `README.md`: detecting the server and asking `ServerFeatures`, signing in
  through the loopback listener or an out-of-band code, reading a timeline, its next page and a
  thread, posting with an idempotency key and with media, streaming with gap filling after a
  reconnect, and handling errors and rate limits. Every example is run by a test.
- The console sample (`samples/MastoSharp.Samples.Cli`) detects a server, signs in, reads the
  home timeline and a thread, and streams the user's events; its `--self-test`, which needs no
  server, is what CI runs on the NativeAOT build.
- `MastodonClient.Conversations`: the user's private mentions grouped into conversations, a page
  at a time, removing one from the list, and marking one read (Mastodon 2.6).
- `MastodonClient.Markers`: the read markers of the home timeline and the notifications, read
  for one or both and saved for one or both, with the new `Marker` and `TimelineMarkers` models
  (Mastodon 3.0). A marker another client saved at the same moment is a
  `MastodonConflictException`, after which the caller reads the markers again and retries.
- `MastodonClient.Statuses`, further: editing a status (`EditAsync` with `EditStatusParameters`,
  which replaces the status as Mastodon expects, and `MediaAttributeParameters` to describe or
  refocus media already attached to it, under `RequireMediaDescriptions` too); its revisions
  (`GetHistoryAsync`, returning `StatusEdit`s) and its source (`GetSourceAsync`, a
  `StatusSource` with the format it was written in, such as Markdown, where the server says);
  translating it (`TranslateAsync`, a `StatusTranslation` with its content warning, poll options
  and media descriptions); pinning and unpinning it, and muting and unmuting its conversation;
  and, on Mastodon 4.5, the statuses that quote it (`GetQuotesAsync`), revoking a quote
  (`RevokeQuoteAsync`) and setting its quote policy alone (`SetQuotePolicyAsync`).
- `MastodonClient.Polls`: a poll and voting in it (Mastodon 2.8).
- `MastodonClient.ScheduledStatuses`: the user's scheduled statuses a page at a time, one by
  its ID, moving one to another time, and canceling one (Mastodon 2.7).
- `MastodonClient.Accounts`, further: an account by its ID, several at once (Mastodon 4.3), by
  its handle (`LookupAsync`) and by search (`SearchAsync` with `AccountSearchParameters`); its
  followers and the accounts it follows, a page at a time; the user's relationships with
  accounts (the new `Relationship` model, with who blocks whom, follow requests both ways and a
  mute's end) and their familiar followers (`FamiliarFollowers`); following (with
  `FollowParameters`: reblogs, notifications and languages), unfollowing, removing a follower,
  blocking, muting (with or without notifications, for a duration) and their undoing, and a
  private note on an account; featuring an account on the profile (`EndorseAsync` and
  `UnendorseAsync`, which choose Mastodon 4.4's endpoints or the older ones from the server),
  an account's featured accounts and the user's own; an account's featured hashtags
  (`FeaturedTag`) and the user's lists that hold it (`MastodonList`, with the
  `ListRepliesPolicy` open enum); registering an account with an app token (`RegisterAsync` with
  `RegistrationParameters`, whose `ToString` leaves the password out; deprecated by Mastodon 5.0
  in favor of the OAuth sign-up, still the way on other servers), and sending the confirmation
  e-mail again (`ResendConfirmationEmailAsync`).
- The user's own profile and preferences: `Accounts.UpdateCredentialsAsync` changes the account
  (`UpdateCredentialsParameters`: the display name, bio, avatar and header with their
  descriptions, the profile's fields and settings, and the posting defaults), as JSON or, with
  an image, as a multipart form, sending only what is given; `Accounts.GetPreferencesAsync`
  reads the user's preferences (`UserPreferences`, with the `MediaDisplay` open enum);
  `MastodonClient.Profile` reads and changes the profile as written on Mastodon 4.6 (`Profile`,
  `UpdateProfileParameters`, with its Media and Featured tabs), and removes the avatar or the
  header image (Mastodon 4.2).
- `MastodonClient.Lists`: the user's lists (custom feeds, in Mastodon 5.0's interface), one by
  its ID, creating and changing one (`ListParameters`: the title, the `ListRepliesPolicy` and, on
  Mastodon 4.2, whether it is exclusive), deleting one, and its members: a page at a time (or all
  at once, with a limit of 0), adding them and removing them.
- `MastodonClient.Filters` (filters v2, Mastodon 4.0): the user's filters, creating and changing
  one (`FilterParameters`: the title, the contexts, the `FilterAction`, `blur` included, the
  expiry, and keywords added, changed or removed in the same request through
  `FilterKeywordParameters`), deleting one, and a filter's keywords and statuses one by one.
- `MastodonClient.LegacyFilters` (filters v1, for servers without v2): the user's `LegacyFilter`
  list, creating, changing (`LegacyFilterParameters`) and deleting one.
- `MastodonClient.FollowRequests`: the accounts asking to follow the user, a page at a time,
  and accepting or rejecting each.
- `MastodonClient.Blocks` and `MastodonClient.Mutes`: the accounts the user blocks or mutes, a
  page at a time; a muted account is a `MutedAccount`, with when its mute ends.
- `MastodonClient.DomainBlocks`: the servers the user blocks, a page at a time, and blocking or
  unblocking one.
- `MastodonClient.Reports`: reporting an account to the moderators (`ReportParameters`: its
  posts, and on Mastodon 4.6 its collections, a comment, forwarding to its server, the
  `ReportCategory` and the rules it broke), returning the `Report`.
- `MastodonClient.Tags`: a hashtag by its name (`Tag`, with whether the user follows and
  features it), following and unfollowing it (Mastodon 4.0), the hashtags the user follows, a
  page at a time, and featuring or unfeaturing one by its name (Mastodon 4.4).
- `MastodonClient.FeaturedTags`: the hashtags the user features on their profile
  (`FeaturedTag`), featuring one, removing one by its ID, and the hashtags the server suggests
  featuring.
- `MastodonClient.Search`: searching for accounts, statuses and hashtags at once
  (`SearchParameters`, with `SearchType`), paged by offset, into `SearchResults`.
- `MastodonClient.Trends`: the hashtags, statuses and links trending on the server, paged by
  offset; a trending link is a `TrendsLink`, which derives from `PreviewCard` and adds its daily
  history.
- `MastodonClient.Directory`: the profile directory (`DirectoryParameters`, with
  `DirectoryOrder`), paged by offset.
- `MastodonClient.Suggestions`: the accounts the server suggests following, as
  `AccountSuggestion` with its `AccountSuggestionSource` reasons, the older list without reasons
  for servers that have only it, and removing an account from the suggestions.
- `MastodonClient.Notifications`, further: the notification policy (Mastodon 4.3), read and
  changed (`NotificationPolicyParameters`), each setting a `NotificationPolicyValue` (accept,
  filter or drop), with a summary of what waits; the filtered notification requests, a page at a
  time or one by one, accepting or dismissing one or several at once, and whether accepted ones
  have been merged yet.
- `MastodonClient.Collections` (Mastodon 4.6): creating, reading, changing and deleting
  collections of accounts a user recommends (`CollectionParameters`), an account's collections
  and the collections it is featured in, adding and removing accounts, and withdrawing from
  another user's collection. `Collection`, `CollectionItem` (with the `CollectionItemState` open
  enum), `CollectionWithAccounts` and `ShallowTag`; `Status.TaggedCollections`, and the
  `Collection` of a collection notification and notification group.
- A 422 whose error object is nested in an outer `error` (Mastodon's collection methods) now
  gives its message and field details to `MastodonValidationException`.
- `MastodonClient.Announcements`: the server's announcements (`Announcement`, with
  `AnnouncementAccount`, `AnnouncementStatus` and `AnnouncementReaction`), dismissing one, and
  adding and removing emoji reactions; on Mastodon 5.0, `Announcement.ReactionsAllowed`, and a
  refused reaction is a `MastodonBadRequestException`. The user stream's `announcement`,
  `announcement.reaction` and `announcement.delete` events are now `AnnouncementEvent`,
  `AnnouncementReactionEvent` and `AnnouncementDeleteEvent` instead of `UnknownStreamEvent`.
- `MastodonClient.AnnualReports` (Mastodon 4.3): the user's annual reports (Wrapstodon) as
  `AnnualReportsResults`, one year's report, its `AnnualReportState` (4.6), generating it (4.6)
  and marking it read. `AnnualReport.Data` is passed on as a `JsonElement`.
- `MastodonClient.Push`: the token's Web Push subscription (`WebPushSubscription`), subscribing
  (`PushSubscriptionParameters`, with RFC 8291 encryption on Mastodon 4.4), reading, changing its
  `PushAlerts` and `PushPolicy`, and unsubscribing. In `Oire.MastoSharp.Push`, `WebPushKeys`
  makes, exports and imports the receiver's keys, and `WebPushDecryptor` decrypts a push in
  either encoding (`aes128gcm` and the older `aesgcm`) into a `PushNotification`, failing with
  `WebPushDecryptionException`. `ServerFeature.StandardWebPush` answers for the RFC 8291 encoding.
- `MastodonClient.Admin`, the moderation API, in `Oire.MastoSharp.Admin`: `Admin.Accounts` reads
  the server's accounts as `AdminAccount` (with `AdminIp`, and the user's `Role`), a page at a
  time through the v2 list (`AdminAccountParameters`, with the `AdminAccountOrigin`,
  `AdminAccountStatus` and `AdminAccountPermissions` open enums) or, on servers before
  Mastodon 3.5, the v1 list (`GetLegacyAsync`, `AdminLegacyAccountParameters`), and one by its ID;
  approves and rejects sign-ups, deletes a suspended account's data, acts against an account
  (`ActAsync`, `AdminAccountActionParameters` with the `AdminAccountAction` open enum), and
  enables, unsilences, unsuspends and unmarks it as sensitive. `Admin.Reports` reads the reports
  as `AdminReport`, a page at a time (`AdminReportParameters`, the `unresolved` filter of
  Mastodon 4.6 included) and one by its ID, changes a report's category and rules, assigns it to
  the user or to no one, and resolves and reopens it. `ServerFeature.AdminAccountsV2` and
  `ServerFeature.AdminReportsUnresolvedFilter` answer for the v2 account list and the new filter.
- The rest of the moderation API on `MastodonClient.Admin`: `DomainBlocks` (`AdminDomainBlock`,
  created and changed with `AdminDomainBlockParameters`; `DomainBlockSeverity` gains `Noop`),
  `DomainAllows` (`AdminDomainAllow`), `EmailDomainBlocks` (`AdminEmailDomainBlock`, with its
  history and Mastodon 4.3's sign-ups with approval), `IpBlocks` (`AdminIpBlock`, the
  `AdminIpBlockSeverity` open enum, `AdminIpBlockParameters`) and `CanonicalEmailBlocks`
  (`AdminCanonicalEmailBlock`, blocking by address or by hash, and testing an address), each
  listed a page at a time, read by its ID, created and lifted; `Trends`, the trending links,
  statuses and hashtags as moderators see them (`AdminTrendsLink`, `AdminTrendsStatus`,
  `AdminTag`), allowing and refusing each, and the link publishers (`AdminLinkPublisher`);
  `Tags`, the server's hashtags (`AdminTag`, changed with `AdminTagParameters`); `Metrics`, the
  dashboard's dimensions, measures and retention (`AdminDimension`, `AdminMeasure`, `AdminCohort`
  and their data, with the `AdminDimensionKey`, `AdminMeasureKey` and `AdminCohortFrequency`
  open enums, `AdminDimensionParameters` and `AdminMeasureParameters`), over a period of
  `DateOnly` dates sent in ISO 8601; and `ServerChecks`, Mastodon 5.0's server checks
  (`AdminServerCheck`, with the `AdminServerCheckKey`, `AdminServerCheckStatus`,
  `AdminServerCheckSeverity` and `AdminServerCheckCategory` open enums).
  `ServerFeature.AdminTrendsReview` answers for allowing and refusing trends (Mastodon 4.2), and
  `Status` is now a plain record, so that `AdminTrendsStatus` can derive from it.
- Emoji reactions on posts, in `Oire.MastoSharp.Extensions` (`ServerFeature.EmojiReactions`):
  `Status.EmojiReactions`, one list of `EmojiReaction` on every server, read from whichever field
  it sends them in (`emoji_reactions` on Fedibird and Akkoma, `reactions` on Iceshrimp.NET and
  Sharkey, `pleroma.emoji_reactions` on Akkoma, Pleroma and Mitra), each name written the same
  way; and `MastodonClient.Reactions`: `ReactAsync`, `UnreactAsync` and `GetAsync` (the
  reactions with their accounts, `EmojiReactionAccounts`), on each server's own paths: Pleroma's
  on Akkoma, Pleroma and Mitra, Fedibird's, and those of Iceshrimp.NET's, Sharkey's and
  Firefish's Mastodon layers. On any other server, Mastodon included, they throw a
  `NotSupportedException` before any request.
- The other servers' extensions, in `Oire.MastoSharp.Extensions` and on the models: Pleroma's
  chats (`MastodonClient.Chats`: `Chat`, `ChatMessage`, `ChatMessageParameters`, listing,
  starting, reading, sending, deleting, marking read and pinning; the
  `NotificationType.PleromaChatMention` notification with `Notification.ChatMessage`; the
  `ChatUpdateEvent` stream event and `StreamName.UserPleromaChat`); Akkoma's bubble timeline
  (`Timelines.GetBubbleAsync`); local-only posts (`PostStatusParameters.LocalOnly` on glitch-soc,
  Hometown and GoToSocial, `StatusVisibility.Local` on Akkoma and Pleroma, and
  `Status.LocalOnly`, which reads both); Akkoma's and Pleroma's expiring posts
  (`PostStatusParameters.ExpiresIn`, `Status.ExpiresAt`); their quotes (posting sends `quote_id`
  to Akkoma and Pleroma, and `Status.Quote` also reads the quoted status Akkoma and Fedibird
  send and Pleroma's `pleroma.quote`); GoToSocial's interaction policies
  (`Status.InteractionPolicy`, `PostStatusParameters.InteractionPolicy`, `InteractionPolicy`,
  `InteractionPolicyRule`, the `InteractionPolicyValue` open enum,
  `MastodonClient.InteractionPolicies` for the defaults, and `MastodonClient.InteractionRequests`
  to read, accept and reject the interactions waiting for approval); and the fields of Akkoma's
  and Pleroma's `pleroma` objects a client can use: `Status.PlainTextContent`,
  `PlainTextSpoilerText`, `ConversationId`, `DirectConversationId`, `InReplyToAccountAcct`,
  `ParentVisible` and `PinnedAt`; `Account.IsAdmin`, `IsModerator`, `BackgroundImage`,
  `AcceptsChatMessages`, `Favicon`, `UnreadConversationCount` and `UnreadNotificationsCount`;
  and `Marker.UnreadCount`.
- `ServerFeatures` answers for the other servers: GoToSocial, Akkoma, Pleroma, Friendica, Mitra,
  Iceshrimp.NET, Sharkey, Pixelfed and Fedibird each have a table, written from their
  documentation, changelogs and source code, that gives each feature the release that added it,
  says where the server lacks it, and leaves it `Unknown` where no source settles it or the
  server has it only in part; glitch-soc and Hometown, known by their build label, are answered
  for the features Mastodon lacks (local-only posts and the rest).
- What those tables' sources showed about the other servers: posting a quote sends `quote_id`
  to Mitra, Fedibird, Friendica and Sharkey too, and Mastodon's `quoted_status_id` to Pleroma
  2.10.0 and Akkoma 3.18.0 and later, which keep `quote_id` only as a deprecated alias;
  Fedibird's expiring posts (`Status.ExpiresAt` reads its top-level `expires_at`);
  `Notifications.GetByIdAsync` and `DismissAsync` use Sharkey's singular
  `/api/v1/notification/:id`; and an instance document's
  `3.0.0 (compatible; Sharkey 2025.4.8; like Akkoma)` is read as Sharkey 2025.4.8.
- What the live suite against GoToSocial and Mastodon 5.0 in Docker found: a notification
  group's `most_recent_notification_id`, which Mastodon 5.0 sends as a number, is read as a
  string; 410 (Gone), which GoToSocial answers for a deleted post, is a
  `MastodonNotFoundException` like 404, with the status kept in `StatusCode`; streaming from an
  `http` server whose instance gives a `wss` address on the same host and port (GoToSocial over
  plain HTTP) connects over `ws`; and `Collections.CreateAsync` requires
  `CollectionParameters.Sensitive` and `Discoverable`, which Mastodon 5.0 refuses a new
  collection without, and refuses a null one with an `ArgumentException` before sending anything.

[Unreleased]: https://github.com/Oire/masto-sharp/commits/master
