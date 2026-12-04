# MastoSharp: a Mastodon Client Library for .NET

## Overview

Build `Oire.MastoSharp`, an open-source (Apache-2.0) Mastodon API client for .NET 10, published on nuget.org from its own public repository, `Oire/masto-sharp`. It is written for what a full-featured client needs, and covers the whole client API, not a subset: sign-in and sign-up, every timeline, notifications, posting with media, polls and quotes, threads, collections, announcements, streaming with reconnection, the account, list and filter management around them, Web Push subscriptions and the moderation (admin) API. It works with Mastodon and its forks (glitch-soc, Hometown, Fedibird) and with every server that implements Mastodon's client API (GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET, Sharkey, Pixelfed and others), covers the extensions those servers add (emoji reactions, chats, the bubble timeline, local-only posts, Markdown and HTML posting, interaction policies), and tells the caller which server it is talking to, so the caller can offer only what that server supports. Misskey's own API, which is not Mastodon's, is out of scope: a Misskey server without a Mastodon-compatible layer is detected and reported as unsupported.

The library has no UI and no user-facing text. It is built on `HttpClient` and `ClientWebSocket`, every model is source-generated System.Text.Json, every call is async and takes a `CancellationToken`, a client is safe to share between threads, and the package is trimming- and NativeAOT-compatible.

Nothing is published before the plan's end: the first release is `1.0.0`, tagged at Task 34 once the whole API is built, its public surface reviewed (Task 33) and the live suite green against real servers (Task 32). There are no previews.

After this plan:

- The public repository `Oire/masto-sharp` exists, laid out like Oire's other open-source .NET libraries (copied from `Oire/sharp-moji`, with the release refinements of `Oire/winforms-native-controls` and the Docker test servers of `Oire/sharp-sync`): `.editorconfig`, `.gitattributes`, `GitVersion.yml`, `global.json`, Dependabot, a CI workflow on Linux, Windows and macOS, a release workflow that publishes to nuget.org through Trusted Publishing on a `v*` tag, `docker-compose.test.yml`, `README.md`, `CHANGELOG.md`, `CLAUDE.md`, `TESTING.md`, `LICENSE`, `NOTICE` and `icon.png`.
- `MastodonAuthorization` registers an app, builds an authorization URL with PKCE (for signing in, or for signing up through OAuth on Mastodon 5.0), exchanges the code for a token through a loopback redirect (`LoopbackRedirectListener`) or an out-of-band code the user pastes, gets an app token, and revokes tokens.
- `ServerDetector` starts from what the user typed (a domain, a URL or a handle), follows nodeinfo, host-meta and WebFinger to the server that actually serves the API, and returns a `ServerInfo` (the software, from an open list that knows every server above, with a parsed `ServerVersion`, Mastodon's API version, the post formats it accepts, and the API base URI to use); `ServerFeatures` answers whether a server supports each feature the library covers.
- `MastodonClient` covers timelines (the home timeline's 5.0 filters included), statuses (threads, quotes, polls, scheduled posts, edits, translation and post formats included), media upload v2 with processing status, notifications (plain and grouped) and the notification policy, conversations, markers, accounts and relationships, registration, the user's own profile and preferences, lists, filters v2 and v1, follow requests, blocks, mutes, domain blocks, reports, tags, search, trends, the directory, suggestions, collections, announcements, annual reports, Web Push subscriptions, the instance and its custom emoji, the admin API, and the extensions of the other servers.
- `StreamingConnection` streams the user, public, hashtag, list and direct streams over WebSockets, reconnects with backoff, and tells the caller, in order with the other events, when it was disconnected and reconnected, so the caller can fetch what it missed (`Pagination.FetchNewerAsync`).
- Errors are typed: 400, 401, 403, 404, 409, 422, 429 (with its retry delay) and server errors each have their own exception, connection failures and timeouts another, and every response's rate-limit headers are readable.
- Tests run against JSON fixtures through a fake `HttpMessageHandler` and a fake WebSocket transport; a live suite runs against GoToSocial and Mastodon in Docker, in CI on Ubuntu and locally through Docker Desktop.
- `1.0.0` is on nuget.org.

## Done when

- [ ] the repository's skeleton matches the house layout, and CI runs format check, build, test, a Release build, a pack rehearsal and a NativeAOT publish of the sample on Linux, Windows and macOS, and passes (CI run)
- [x] every source file in `src/`, `tests/` and `samples/` declares exactly one type, top-level and named after the file, and no type is nested in another; the one exception is a `Program.cs` of top-level statements (`SourceLayoutTests`)
- [ ] no C# identifier is snake_case: the wire's snake_case comes only from `MastodonJsonContext`'s naming policy, `QueryBuilder` and `WireNames` (review at Task 33)
- [x] every public member has an XML doc comment and an entry in `PublicAPI.Unshipped.txt` (`PublicAPI.Shipped.txt` once 1.0.0 is tagged); the build fails on a public member without either (build)
- [x] `MastodonClient` sends the token only in the `Authorization` header of each request, never logs it, never changes a shared `HttpClient`, and is safe to call from several threads at once (tests)
- [x] every non-success response maps to its typed exception (400 included) with the server's `error`, `error_description` and, for 422, its field details; 429 carries the delay from `Retry-After` or `X-RateLimit-Reset`; a connection failure, the request timeout, and a caller `HttpClient`'s own timeout are a `MastodonConnectionException`, and only the caller's own cancellation stays an `OperationCanceledException` (tests)
- [ ] `Link` headers become `Page<T>.Next` and `Page<T>.Previous`, including the opaque IDs of favorites, bookmarks, blocks, mutes and follow requests; `Pagination.FetchNewerAsync` returns everything newer than a known ID, oldest first, and says when it stopped early (tests)
- [ ] app registration, the authorization URL (with PKCE where the server allows it, and with Mastodon 5.0's `prompt` and `invite_code` for signing up), the code exchange, the out-of-band code (a bare code or a pasted URL), the loopback listener (a real request over `127.0.0.1`, an idle browser connection before it, the state checked), the app token and token revocation work; Unix-second times read correctly, with 0 meaning "never" for a client secret (tests; manual sign-in at the checkpoints)
- [x] server detection names Mastodon (glitch-soc, Hometown and Fedibird included), GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET, Sharkey, Firefish, Pixelfed and the other names in *Technical details* (*Server detection*) from nodeinfo 2.0 and 2.1, and from the instance document when nodeinfo is missing (GoToSocial without nodeinfo included); a name it does not know is kept as reported; a server with nodeinfo but no Mastodon API (Misskey) is a `MastodonApiNotSupportedException` naming the software; it finds the API host of a split-domain server from the domain or handle the user typed; and it parses each server's version format, git-describe builds and prereleases included (tests over fixtures)
- [ ] `ServerFeatures` gives Supported, Unsupported or Unknown for every `ServerFeature`, comparing only the major, minor and patch numbers: for Mastodon by version and API version, for the other servers in the feature table from their documentation, and for post formats from the instance document (tests)
- [ ] every method has a request test (method, path, query or body), and every method that returns an entity has a parsing test over a fixture (tests)
- [ ] open-ended string values (notification types, visibility, quote states, media types and the rest) keep values the library does not know instead of failing to parse; a missing or `null` collection reads as empty (tests)
- [ ] every model round-trips through the public `MastodonJsonContext`: a fixture parsed, serialized, parsed again and serialized again gives the same JSON text both times (tests)
- [ ] streaming parses every event type, multiplexes subscriptions on one socket where the server supports it, reconnects with backoff and jitter, yields `DisconnectedEvent` and `ConnectedEvent` (with `IsReconnect`) in order with the other events, reports dropped events as one `EventsDroppedEvent` with their count, stops for good on a 401 handshake, and detects a dead connection through keep-alive; every event type has a public constructor, and a caller-built event passed through the public `InMemoryStreamingTransport` comes out of `ReadEventsAsync` unchanged (tests with `InMemoryStreamingTransport` and a loopback Kestrel server)
- [ ] media upload v2 polls an upload the server is still processing until it is ready, with a timeout and cancellation, and reports bytes sent; with `RequireMediaDescriptions` on, an upload without a description is refused before anything is sent (tests)
- [ ] every endpoint and entity on docs.joinmastodon.org's *Methods* and *Entities* pages as of Mastodon 5.0 has its method and model, the deprecated registration included, each checked off in `docs/coverage.md` with the task that added it (review at Task 33)
- [ ] the extensions of the other servers (emoji reactions on posts, Pleroma's chats, Akkoma's bubble timeline, local-only posts, post formats, GoToSocial's interaction policies) have their methods and fields, gated by `ServerFeatures` (tests)
- [ ] the console sample detects a server, signs in, reads the home timeline and streams it, and publishes and runs under NativeAOT with no trimming warning (CI and manual)
- [ ] **checkpoint:** the maintainer has signed in through the sample against a real server, with the loopback redirect and with an out-of-band code (manual, Task 13)
- [ ] the live suite passes in CI against GoToSocial and Mastodon in Docker on Ubuntu, and locally through Docker Desktop; it skips where `MASTOSHARP_LIVE_SERVER` is not set (CI run; Task 32)
- [ ] `README.md`, `CHANGELOG.md`, `CLAUDE.md` and `TESTING.md` describe the library as built
- [ ] all validation commands pass
- [ ] **checkpoint:** `v1.0.0` is tagged and `1.0.0` is on nuget.org, with the public API moved to `PublicAPI.Shipped.txt` (manual, Task 34)

## Validation commands

Run from the repository root. All of them are CI steps (`.github/workflows/dotnet.yml`).

- restore: `dotnet restore`
- format check: `dotnet format --verify-no-changes --no-restore`
- build: `dotnet build --no-restore`
- test: `dotnet test --no-build`
- release build: `dotnet build -c Release --no-restore`
- pack rehearsal: `dotnet pack src/MastoSharp/MastoSharp.csproj --no-build -c Release -o artifacts-rehearsal`
- NativeAOT publish: `dotnet publish samples/MastoSharp.Samples.Cli -c Release -p:PublishAot=true`

The live suite is not a validation command: it runs only with `MASTOSHARP_LIVE_SERVER` and `MASTOSHARP_LIVE_TOKEN` set, which CI's `live` job does once Task 32 adds the Docker servers, and which `scripts/Run-LiveTests.ps1` does locally.

## Context

- **What exists:** nothing yet. The repository is created at Task 1; this plan is its first, `docs/plans/001-mastosharp-library.md`.
- **Where it runs:** on the Windows host, in Git Bash and PowerShell, like every Oire plan. The live suite's servers run in Docker containers: locally in Docker Desktop, whose engine runs in its own WSL 2 distribution (`docker-desktop`), so WSL 2 must be installed and running (it is on the maintainer's machine); in CI on the Ubuntu runner. Every command, `docker` included, is still typed on Windows: the `docker` CLI talks to the engine in WSL, and Docker Desktop forwards each published port to Windows' `localhost`. Nothing is run inside a WSL shell.
- **The house layout, read before Task 2** (local clones under `C:/repos/Oire/`):
  - `sharp-moji` (`Oire.SharpMoji`) is the pattern for a cross-platform library: `.editorconfig` (LF, 120 columns, file-scoped namespaces, braces on the same line, `csharp_space_before_colon_in_inheritance_clause = false`, Roslynator's `RCS1090` with `roslynator_configure_await = true` so library code uses `ConfigureAwait(false)`), `.gitattributes` (LF everywhere, CRLF for `.bat` and `.cmd`, binaries marked), `.gitignore` (Visual Studio's, plus `.claude/settings.local.json`), `SharpMoji.slnx`, `src/SharpMoji/SharpMoji.csproj` (`net10.0` only, `IsAotCompatible`, `IsTrimmable`, `EnableTrimAnalyzer`, `TreatWarningsAsErrors` on every build, `GenerateDocumentationFile`, the package metadata, SourceLink, `snupkg` symbols, `GitVersion.MsBuild`, `Roslynator.Analyzers`, `Microsoft.CodeAnalysis.PublicApiAnalyzers` with `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`), a console sample used as the trim and AOT smoke test, `tests/SharpMoji.Tests/ReadmeExampleTests.cs`, `.github/workflows/dotnet.yml` (a matrix of `ubuntu-latest`, `windows-latest` and `macos-latest`, the NativeAOT prerequisites on Ubuntu, the trimmed and AOT publish of the sample and a run of the AOT build), the "BEFORE THE FIRST RELEASE" block at the top of `.github/workflows/release.yml` (the `nuget` environment, the `NUGET_USER` secret, the Trusted Publishing policy), `CLAUDE.md`, `README.md` (badges, *Install*, *Usage*), `CHANGELOG.md` (Keep a Changelog), `NOTICE` and `icon.png` (the Oire logo, which every house library ships).
  - `sharp-sync` (`Oire.SharpSync`) is the pattern for tests against real servers in Docker, and only for that (it is otherwise older: .NET 8, a `.sln`, no Trusted Publishing): `docker-compose.test.yml` with a health check per service; the Ubuntu job of `.github/workflows/dotnet.yml` that removes stale volumes, starts the services, waits for each to be healthy, prepares them, runs the whole suite with the services' variables set, prints the services' logs on failure and stops them in an `always()` step, while Windows and macOS run the unit tests and the integration tests skip; `scripts/run-integration-tests.ps1` and `.sh`; and `TESTING.md`. Its sample also shows why this one's namespace is not `…Samples.Console`: inside `SharpSync.Samples.Console`, `Console` names the namespace, so every call there is written `System.Console.WriteLine`.
  - `winforms-native-controls` (`Oire.WinForms.NativeControls`) has the later refinements, which win where the two differ: `global.json` (SDK `10.0.301`, `rollForward: latestPatch`), read by `actions/setup-dotnet` through `global-json-file`; `GitVersion.yml` with `assembly-versioning-format: '{Major}.0.0.0'` and `assembly-informational-format: '{SemVer}'`, so a prerelease label, should one ever be used, survives in the informational version; workflow `permissions: contents: read` and `concurrency` groups; a Release build and a pack rehearsal in CI; `.github/workflows/release.yml` with a `release` concurrency group, `timeout-minutes`, the `nuget` environment, `NuGet/login@v1` Trusted Publishing, release notes from `CHANGELOG.md` through `scripts/Get-ChangelogSection.ps1` with `--generate-notes` as the fallback, and a GitHub prerelease for any version with a `-` label or a major version of 0; `.github/dependabot.yml` (NuGet and GitHub Actions, weekly, grouped), `.github/release.yml` (the categories `--generate-notes` uses), `.github/PULL_REQUEST_TEMPLATE.md`; the csproj's `<Title>`, `CHANGELOG.md` packed under `docs/` with `PackageReleaseNotes` pointing at it, and the comment on turning on `EnablePackageValidation` after 1.0; and AwesomeAssertions in the test project in place of FluentAssertions, whose version 8 is no longer free.
  - **One exception to "the later refinements win":** `winforms-native-controls` turns `TreatWarningsAsErrors` on only on CI; this library follows `sharp-moji` and turns it on for every build, so a warning never survives a local build to fail CI later.
  - `net-flux` and Oire's fork of `refractor` were looked at and add nothing to the above.
- **References** (read the pages for a task's endpoints before writing it, with their *Version history*):
  - Mastodon's API documentation, <https://docs.joinmastodon.org/>, *Methods* and *Entities*, and the developer notes for 4.4, 4.5, 4.6 and 5.0 on <https://blog.joinmastodon.org/> ("Mastodon 5.0 for Developers", 2026-11-26). As checked on 2026-12-03, the current release is 5.0.0 (2026-12-02), `api_versions.mastodon` 12. Where the blog and the documentation differ, the documentation wins (the blog calls `allow_nonfunctional` `allow_functional`).
    - 4.3: grouped notifications (`/api/v2/notifications`), the notification policy, annual reports (`GET /api/v1/annual_reports`, `POST …/:year/read`).
    - 4.4: quotes readable (`Status.quote`, a `Quote` or a `ShallowQuote`), `GET /api/v1/annual_reports/:year`.
    - 4.5 (API version 7): quotes writable (`quoted_status_id` and `quote_approval_policy` on posting, `GET /api/v1/statuses/:id/quotes`, `POST /api/v1/statuses/:id/quotes/:quoting_status_id/revoke`, `PUT /api/v1/statuses/:id/interaction_policy`).
    - 4.6 (API versions 8 to 11): `supported_types[]` and the `fallback` attribute on notifications; `GET` and `PATCH /api/v1/profile`; `exclude_direct` on an account's statuses; annual reports' `GET …/:year/state` and `POST …/:year/generate` (version 8); collections (version 10: the `/api/v1/collections` methods, `Collection`, `CollectionItem`, the `added_to_collection` and `collection_update` notification types, `Notification.collection`, `Status.tagged_collections`); `Instance.wrapstodon`; `avatar_description` and `header_description` on `update_credentials` (4.6.1, version 11).
    - 5.0 (version 12): `exclude_direct`, `exclude_reblogs`, `exclude_quotes` and `exclude_replies` on the home timeline; `prompt` (`create` or `login`) and `invite_code` on `/oauth/authorize`, and `prompt_values_supported` in the server metadata, for signing up through OAuth; `POST /api/v1/accounts` deprecated in its favor; `allow_nonfunctional` on `verify_credentials` and `CredentialAccount.state` (an `AccountState`: `functional`, `confirmed`, `approved`, `error`, `error_code`); `source[spoiler_field]` on `update_credentials`; `Announcement.reactions_allowed`, and a 400 from the announcement reaction endpoints when reactions are off; `configuration.collections` in the instance (`max_items`, `max_name_length`, `max_description_length`); `GET /api/v2/admin/server_checks`; `vapid_key` removed from `Application` (the instance's `vapid_public_key` has it since 4.3); authentication errors answered with 422 instead of 200; an empty search answered with 400. The collection routes under `/v1_alpha` are gone; the library never used them.
  - The other servers' API documentation, for their differences from Mastodon, their extensions and the feature table (Task 31): GoToSocial (<https://docs.gotosocial.org/>, its Swagger document), Akkoma (<https://docs.akkoma.dev/>), Pleroma (<https://docs-develop.pleroma.social/>), Friendica (its `doc/API-Mastodon.md`, which lists the Mastodon endpoints it implements, and those it answers with empty data), Mitra (its `docs/` on Codeberg), Iceshrimp.NET and Sharkey (their repositories' API notes and changelogs), Pixelfed (its Mastodon API notes), Fedibird (its emoji-reaction endpoints). Firefish was archived in 2024; servers still running it are detected and treated like Sharkey.
  - NodeInfo 2.0 and 2.1 (<https://nodeinfo.diaspora.software/>): `/.well-known/nodeinfo` links to the document, whose `software.name` and `software.version` name the server. Host-meta (RFC 6415, `/.well-known/host-meta`, whose `lrdd` template names the WebFinger host) and WebFinger (RFC 7033, `/.well-known/webfinger?resource=acct:…`), which split-domain servers answer on the handle's domain.
  - RFC 7636 (PKCE), RFC 8252 (OAuth for native apps: loopback redirects on `127.0.0.1` with any port), RFC 8414 (authorization server metadata, which Mastodon serves at `/.well-known/oauth-authorization-server` since 4.3).
- **Packages** (latest stable versions; every license fits Apache-2.0 redistribution and closed-source applications that reference the package):
  - library: `Microsoft.Extensions.Logging.Abstractions` (MIT), for an optional `ILogger`. Build-only, never dependencies of the package: `GitVersion.MsBuild` (MIT), `Roslynator.Analyzers` (Apache-2.0), `Microsoft.CodeAnalysis.PublicApiAnalyzers` (MIT), `Microsoft.CodeAnalysis.Analyzers` and `Microsoft.CodeAnalysis.NetAnalyzers` (MIT). Nothing else: HTTP, WebSockets, JSON, PKCE hashing and the loopback listener are all in the BCL.
  - tests only: `xunit` (Apache-2.0), `xunit.runner.visualstudio` (Apache-2.0), `Microsoft.NET.Test.Sdk` (MIT), `AwesomeAssertions` (Apache-2.0), `Xunit.SkippableFact` (MIT), `Microsoft.Extensions.TimeProvider.Testing` (MIT), `coverlet.collector` (MIT), `Microsoft.CodeAnalysis.CSharp` (MIT) for `SourceLayoutTests`, and the `Microsoft.AspNetCore.App` shared framework (MIT) for the loopback WebSocket server.
- **Where code goes** (each folder is its namespace under `Oire.MastoSharp`; one type per file, named after it, strictly: *Development approach*):
  - `src/MastoSharp/` (namespace `Oire.MastoSharp`): `MastodonClient`, `MastodonClientOptions`, `MastoSharpInfo`, `Paging`, `Page<T>`, `Pagination`, `GapFill<T>`, `MastodonId`, `RateLimitStatus`, and the exceptions.
  - `Api/`: one class per API group (`TimelinesApi`, `StatusesApi` and the rest), reached through `MastodonClient`'s properties, and the parameter records (`PostStatusParameters` and the rest).
  - `Models/`: the entities. `Json/`: `MastodonJsonContext` (public) and the converters. `Auth/`: sign-in. `Servers/`: detection and features. `Streaming/`: the streaming connection and its events. `Http/`: the internal request pipeline and the shared default `HttpClient`. `Push/`: Web Push keys, decryption and the push subscription's parameters (Task 26). `Admin/`: the admin API groups, their parameters and their entities (`Oire.MastoSharp.Admin`), apart from the everyday API, since only moderators use them. `Extensions/`: the API groups the other servers add (emoji reactions, chats), with their entities.
  - `tests/MastoSharp.Tests/`: tests in the same folders; `TestSupport/` (`FakeHttpHandler`, `Fixture`, `LoopbackWebSocketServer`, `CapturingLoggerProvider`; streaming tests use the package's own public `InMemoryStreamingTransport`); `Fixtures/<server>/` (`mastodon`, `gotosocial`, `akkoma`, `pleroma`, and a folder for each other server a fixture is written for); `Live/` (the opt-in suite); `SourceLayoutTests.cs`.
  - `docs/coverage.md`: every method and entity on docs.joinmastodon.org, grouped as the documentation groups them, each with the C# member or type that covers it and the task that added it, and a second part for the other servers' extensions. Each task ticks its lines.
  - `samples/MastoSharp.Samples.Cli/` (namespace `Oire.MastoSharp.Samples.Cli`; not `…Console`, which would hide `System.Console` in every file under it): the sample and the AOT smoke test.

## Development approach

- **Before Task 2,** the repository exists (Task 1) and this plan is in it. Every later task runs on a branch with a pull request.
- **One type per file, strictly:** every class, record, struct, interface, enum, delegate and exception has its own file, named after it, in the library, the tests and the sample alike, and no type is nested in another, private helpers included. A JSON object inside an entity is its own type in its own file, named after its owner (`InstanceConfiguration`, `InstanceStatusesConfiguration`, `MediaMetaSize`), whether or not a task's *Files* list names it: the lists name the main files, and a task adds one file for each part it needs. `SourceLayoutTests` (Task 2) parses every `.cs` file with Roslyn and fails on a file with no type, more than one type, a nested type, or a type named otherwise than the file (a generic type's arity left out: `Page<T>` in `Page.cs`).
- **Names:** C# identifiers are PascalCase (types, members, constants, open-enum values) and camelCase (parameters and locals), never snake_case. Mastodon's wire format is snake_case, and only the wire is: `MastodonJsonContext`'s naming policy (`JsonKnownNamingPolicy.SnakeCaseLower`) turns `SpoilerText` into `spoiler_text` and back, `QueryBuilder` writes query names from the same policy, and a `[JsonPropertyName]` appears only where the policy cannot produce the wire name (the British spellings in `WireNames`, and keys such as `posting:default:visibility`).
- One task at a time; the validation commands pass before the next task starts.
- Every task ships tests for its success and error paths. A request test asserts the method, path, query and body the client sends; a parsing test reads a fixture.
- **Fixtures are written by hand** from the shapes the API documentation describes, with invented content (`example.com` and `example.org` accounts, `alice`, `bob`): never copied from the documentation, never recorded from real people's posts. A fixture for a server's quirk (GoToSocial's ULIDs, Akkoma's version strings, a `pleroma` extension object, a date-only `last_status_at`) goes under that server's folder. When the live suite (Task 32) finds a field or a shape no fixture has, a fixture gets it.
- **No forward references.** A task uses only types it or an earlier task creates.
- **The public API is reviewed.** Every public type and member goes into `PublicAPI.Unshipped.txt` in the task that adds it (`RS0016` fails the build otherwise), with an XML doc comment that says what it does and what a default or `null` means, and, for a member a server version or other servers gate, which `ServerFeature` it needs. Task 33 reviews the whole surface, and Task 34 moves it to `PublicAPI.Shipped.txt` with the 1.0.0 tag.
- **Coverage is tracked:** each task ticks its methods and entities in `docs/coverage.md`.
- **Library code awaits with `ConfigureAwait(false)`** (Roslynator `RCS1090`, an error under `TreatWarningsAsErrors`).
- **No reflection-based JSON.** Every model and request body goes through `MastodonJsonContext`; the trim analyzer and the AOT publish of the sample enforce it.
- **No UI and no user-facing text.** Exception and log messages are plain English for developers. The one page a user may see, the loopback listener's "you can close this window" page, is given by the caller, with an English default.
- **Time and randomness are injectable:** a `TimeProvider` in `MastodonClientOptions` for every delay (media polling, reconnect backoff, rate-limit arithmetic), and an internal seedable `Random` for jitter, which tests reach through `InternalsVisibleTo`.
- **Secrets:** an access token, a client secret, a PKCE verifier and an authorization code never appear in a log message, an exception message or a `ToString()`. A test in each area that handles one captures the logs and asserts it.
- **Checkpoints are stops.** At Tasks 13, 32 and 34 plan-exec stops and hands the maintainer the steps; Task 1 ends with a short stop too, for the maintainer to resume plan-exec in the new repository. Each command the maintainer runs goes on the clipboard (`Set-Clipboard`, checked with `Get-Clipboard -Raw`) and is shown on one line in inline backticks, one command per line. Whatever a checkpoint finds becomes a "➕" task before the next task.
- **No `git mv`:** plain `mv` and `rm`, then `git add` both paths by name.
- Each task adds its line to `CHANGELOG.md` under `[Unreleased]`, so the 1.0.0 notes are ready when its tag is pushed.
- Nothing ships before Task 34, so until then any public name may change freely, without a changelog note for the rename.
- When scope changes, update this plan: new tasks get a "➕" prefix, blockers a "⚠️" prefix.

## Implementation steps

### Task 1: The repository

#### Files
- Create: `docs/plans/001-mastosharp-library.md` (this plan, moved in), `icon.png`
- In the repository the plan was written in: remove the plan's file, and point its plan index at the new repository (step 6)

#### Steps
- [x] plan-exec does this itself, from the working copy the plan was written in:
  1. creates `C:/repos/Oire/masto-sharp` and runs `git init -b master` there;
  2. copies this plan in as `docs/plans/001-mastosharp-library.md`, and `icon.png` from `C:/repos/Oire/sharp-moji/icon.png` (the Oire logo, the same file in `sharp-moji`, `sharp-sync` and `winforms-native-controls`);
  3. searches both files' text for the name of any unannounced product and stops if it finds one: the repository is public from its first push;
  4. commits them on `master` ("Add the first plan and the icon");
  5. creates the public repository and pushes: `gh repo create Oire/masto-sharp --public --source . --push --description "A Mastodon API client for .NET: OAuth, every timeline, notifications, posting, media, streaming, admin, and server detection for Mastodon, GoToSocial, Akkoma, Pleroma, Friendica and other Mastodon-compatible servers."`;
  6. in the repository the plan was written in, removes the plan's file there and points that repository's plan index at `https://github.com/Oire/masto-sharp/blob/master/docs/plans/001-mastosharp-library.md`, in one commit on its `master`, pushed.
- [x] plan-exec stops briefly: the maintainer opens a new session in `C:/repos/Oire/masto-sharp` and starts plan-exec there on `docs/plans/001-mastosharp-library.md`, from Task 2, so the new repository's own `CLAUDE.md` (written at Task 2) governs the rest.

### Task 2: The repository skeleton

#### Files
- Create: `.editorconfig`, `.gitattributes`, `.gitignore`, `global.json`, `GitVersion.yml`
- Create: `LICENSE`, `NOTICE`, `README.md`, `CHANGELOG.md`, `CLAUDE.md`, `docs/coverage.md`
- Create: `Oire.MastoSharp.slnx`
- Create: `src/MastoSharp/MastoSharp.csproj`, `src/MastoSharp/PublicAPI.Shipped.txt`, `src/MastoSharp/PublicAPI.Unshipped.txt`
- Create: `src/MastoSharp/MastoSharpInfo.cs`
- Create: `tests/MastoSharp.Tests/MastoSharp.Tests.csproj`, `tests/MastoSharp.Tests/MastoSharpInfoTests.cs`, `tests/MastoSharp.Tests/SourceLayoutTests.cs`
- Create: `samples/MastoSharp.Samples.Cli/MastoSharp.Samples.Cli.csproj`, `samples/MastoSharp.Samples.Cli/Program.cs`, `samples/README.md`
- Create: `.github/workflows/dotnet.yml`, `.github/workflows/release.yml`, `.github/dependabot.yml`, `.github/release.yml`, `.github/PULL_REQUEST_TEMPLATE.md`, `scripts/Get-ChangelogSection.ps1`

#### Steps
- [x] Copy `.editorconfig`, `.gitattributes` and `.gitignore` from `sharp-moji`, dropping its emoji-specific lines (`*.br`, `.emoji-corpus/`). Copy `global.json` from `winforms-native-controls`; if `dotnet --list-sdks` shows a newer 10.0 feature band, use that version.
- [x] Copy `GitVersion.yml` from `winforms-native-controls` as it is, comments included (`ManualDeployment`, `tag-prefix: '[vV]'`, AssemblyVersion `{Major}.0.0.0`, the file version with the commit distance, the informational version `{SemVer}`, `main` with `increment: None`).
- [x] `LICENSE`: the Apache License 2.0 text, as in `sharp-moji`. `NOTICE`: "MastoSharp (Oire.MastoSharp)", the copyright line ("Copyright © 2026 André Polykanine, Oire Software") and the Apache paragraph from `sharp-moji`'s `NOTICE`, without its third-party data section. `icon.png` is already there (Task 1).
- [x] `MastoSharp.csproj`, after `sharp-moji`'s: `net10.0` only (no multi-targeting, as in every house library); `AssemblyName` and `PackageId` `Oire.MastoSharp`; `RootNamespace` `Oire.MastoSharp`; `Nullable`, `ImplicitUsings`, `AnalysisLevel latest`, `TreatWarningsAsErrors` on every build (the exception in *Context*), `GenerateDocumentationFile`, `IsAotCompatible`, `IsTrimmable`, `EnableTrimAnalyzer`; the package metadata (`Title` "Oire MastoSharp", `Authors`, `Company`, `Product` "MastoSharp", `Description` "A Mastodon API client for .NET covering the whole client API: OAuth sign-in and sign-up, timelines, notifications, posting, media, collections, streaming, Web Push and admin, with server detection and feature gating for Mastodon, GoToSocial, Akkoma, Pleroma, Friendica and other Mastodon-compatible servers. Source-generated JSON; trimming- and NativeAOT-compatible.", `Copyright`, `PackageLicenseExpression Apache-2.0`, project and repository URLs `https://github.com/Oire/masto-sharp`, `PackageTags` `mastodon;fediverse;activitypub;gotosocial;akkoma;pleroma;friendica;oauth;streaming;api-client`, and `PackageReleaseNotes` worded as `winforms-native-controls` words it: the notes are in `CHANGELOG.md`, shipped in the package under `docs/` and published on GitHub); SourceLink and `snupkg` exactly as `sharp-moji` sets them, with its comment on `EnableSourceLink` off CI; `README.md`, `icon.png` and `NOTICE` packed at the root and `CHANGELOG.md` under `docs/`; `winforms-native-controls`' comment on `EnablePackageValidation`, with validation off until 1.0; `InternalsVisibleTo` `MastoSharp.Tests`; the package references in *Context*. No `<Version>`: GitVersion owns it.
- [x] `MastoSharpInfo` (public, static): `Version` (the informational version, read from the assembly attribute) and `UserAgent` (`Oire.MastoSharp/<version>`, with any `+build` metadata dropped, because servers and proxies log the header and a commit hash there helps nobody), the default `User-Agent` product token. It gives the sample something to call until Task 12.
- [x] The test project after `winforms-native-controls`'s: xUnit, AwesomeAssertions (with its comment on why not FluentAssertions), `Xunit.SkippableFact`, `Microsoft.Extensions.TimeProvider.Testing`, `coverlet.collector`, `Microsoft.CodeAnalysis.CSharp`, `IsPackable false`. Test: `MastoSharpInfo.UserAgent` starts with `Oire.MastoSharp/`, carries the version, and has no `+`.
- [x] `SourceLayoutTests` finds the repository root (the folder holding `Oire.MastoSharp.slnx`, walking up from the test assembly), parses every `.cs` file under `src/`, `tests/` and `samples/` (`bin/` and `obj/` left out) with `CSharpSyntaxTree.ParseText`, and fails, naming each offending file, on a file that declares no type, more than one type, or a nested type, or whose type's name (its generic arity left out) differs from the file name. A file of only top-level statements (the sample's `Program.cs`, if written so) is the one exception, and the test names it. Global usings go in the csproj (`<Using Include="…" />`), never in a `GlobalUsings.cs`, which would declare no type. A second test checks that the first one sees at least the files it knows (`MastoSharpInfo.cs`, itself), so a wrong root fails loudly instead of checking nothing.
- [x] `docs/coverage.md`: the checklist of *Where code goes*, written now from docs.joinmastodon.org's *Methods* and *Entities* pages (each line unticked, with the task that will cover it), and the other servers' extensions under their own heading.
- [x] The sample after `sharp-moji`'s console sample, as `MastoSharp.Samples.Cli`: `TreatWarningsAsErrors`, AOT publishing allowed, prints `MastoSharpInfo.Version`. Its output is plain lines with no color and no progress animation, so it reads well with JAWS and NVDA. `samples/README.md` says how to run and publish it.
- [x] `.github/workflows/dotnet.yml`: `sharp-moji`'s three-platform matrix with `winforms-native-controls`'s `permissions`, `concurrency`, `global-json-file` and `timeout-minutes`. Steps: checkout with `fetch-depth: 0`, restore, format check, build, test, Release build, pack rehearsal, the NativeAOT prerequisites on Ubuntu, the trimmed and AOT publish of the sample, and a run of the AOT build. No coverage upload: nothing would read it, as `winforms-native-controls` reasons.
- [x] `.github/workflows/release.yml` and `scripts/Get-ChangelogSection.ps1`: copied from `winforms-native-controls`, the project path and names changed. At the top of `release.yml`, add `sharp-moji`'s "BEFORE THE FIRST RELEASE" block (`sharp-moji`'s `release.yml`, lines 17 to 26: the `nuget` environment restricted to `v*` tags, the `NUGET_USER` secret, the Trusted Publishing policy bound to this repository, `release.yml` and the environment), which `winforms-native-controls`' copy lacks.
- [x] `.github/dependabot.yml`, `.github/release.yml` and `.github/PULL_REQUEST_TEMPLATE.md`: copied from `winforms-native-controls` as they are.
- [x] `CHANGELOG.md`: Keep a Changelog, SemVer, and an empty `[Unreleased]`. `README.md`: badges (build, NuGet, license), a paragraph on what the library is, *Status* ("in development; the first release will be 1.0.0"), *Install*, and *Usage*, filled in at Task 12.
- [x] `CLAUDE.md` for the library, in `sharp-moji`'s shape: *What this is*; *Commands* (the validation commands); *Solution layout*; *Conventions* (`net10.0` only; namespaces `Oire.MastoSharp.*`; one type per file, strictly, as *Development approach* says, enforced by `SourceLayoutTests`; PascalCase and camelCase names, snake_case only on the wire; public models are `sealed record` with `init`, collections are `IReadOnlyList<T>`; every call async with a `CancellationToken` last; `ConfigureAwait(false)`; all JSON through `MastodonJsonContext`; no UI, English exception messages; secrets never logged; American English in names and prose, with Mastodon's wire names kept in one place, see *Technical details*, *Names and spelling*; every endpoint ticked in `docs/coverage.md`); *Versioning* (GitVersion from `v*` tags, the first release 1.0.0, the tag is the point of no return because nuget.org versions are immutable); *Tests* (fixtures by hand with invented content, the live suite against Docker servers). It names no application that uses the library.
- [x] Validation commands pass, and the first pull request's CI run is green on all three platforms. (CI is checked when the pull request opens)
- As built: `global.json` pins SDK 10.0.404, the newest 10.0 feature band installed. `GitVersion.MsBuild` stays on 6.8.2, the house version: 7.0 refuses `GitVersion.yml`'s v6 configuration until the file is migrated. The `Microsoft.Extensions.*` packages stay on their 10.0 line, matching `net10.0`. `docs/coverage.md` was written from the documentation's source repository; endpoints the plan does not name say which task decides, and the three admin endpoints and `instance/languages` the plan names but the documentation's pages lack are listed apart, for their tasks to check.

### Task 3: The client, requests, errors and paging

#### Files
- Create: `src/MastoSharp/MastodonClient.cs`, `MastodonClientOptions.cs`
- Create: `src/MastoSharp/Http/MastodonHttp.cs`, `Http/DefaultHttpClient.cs`, `Http/QueryBuilder.cs`, `Http/LinkHeader.cs`, `Http/RateLimitHeaders.cs`, `Http/ErrorResponse.cs`, `Http/WireNames.cs`
- Create: `src/MastoSharp/Paging.cs`, `Page.cs`, `Pagination.cs`, `GapFill.cs`, `MastodonId.cs`, `RateLimitStatus.cs`
- Create: `src/MastoSharp/ValidationErrorDetail.cs`, `src/MastoSharp/Servers/ServerFeature.cs`, `Servers/FeatureSupport.cs`
- Create: `src/MastoSharp/MastodonException.cs`, `MastodonApiException.cs`, `MastodonBadRequestException.cs`, `MastodonUnauthorizedException.cs`, `MastodonForbiddenException.cs`, `MastodonNotFoundException.cs`, `MastodonConflictException.cs`, `MastodonValidationException.cs`, `MastodonRateLimitException.cs`, `MastodonServerException.cs`, `MastodonConnectionException.cs`, `MastodonResponseException.cs`
- Create: `src/MastoSharp/Json/MastodonJsonContext.cs`, `Json/OpenEnumConverter.cs`, `Json/UnixTimeConverter.cs`, `Json/UnixTimeNeverConverter.cs`
- Create: `tests/MastoSharp.Tests/TestSupport/FakeHttpHandler.cs`, `TestSupport/Fixture.cs`, `TestSupport/CapturingLoggerProvider.cs`
- Create: `tests/MastoSharp.Tests/MastodonClientTests.cs`, `ErrorMappingTests.cs`, `PagingTests.cs`, `PaginationTests.cs`, `MastodonIdTests.cs`, `RateLimitTests.cs`, `Json/UnixTimeConverterTests.cs`

#### Steps
- [x] `MastodonClientOptions` (a `sealed record`):
  - `HttpClient?`: the caller's, never disposed and never changed. Its doc comment tells callers to set `Timeout = Timeout.InfiniteTimeSpan` and `AutomaticDecompression = DecompressionMethods.All` on it, because the library applies its own timeouts and a 100-second `HttpClient.Timeout` would cut a long upload short. When null, the library uses `DefaultHttpClient`: one internal, lazily created, process-wide `HttpClient` over a `SocketsHttpHandler` (`PooledConnectionLifetime` 5 min, `AutomaticDecompression` all) with `Timeout = Timeout.InfiniteTimeSpan`, never disposed. `MastodonClient`, `MastodonAuthorization` and `ServerDetector` all share it, so none of them is disposable and none exhausts sockets.
  - `UserAgent` (default `MastoSharpInfo.UserAgent`; a caller puts its own product token first), `RequestTimeout` (default 30 s, applied per request through a linked token), `UploadTimeout` (default 10 min), `TimeProvider` (default `TimeProvider.System`), `LoggerFactory?`.
- [x] `MastodonClient(Uri baseUri, string? accessToken, MastodonClientOptions? options = null)`: `BaseUri` (normalized to scheme, host and port; the API host, which `ServerInfo.ApiBaseUri` gives), `HasAccessToken`. Without a token it makes anonymous calls (another server's public timeline, its instance document). A client never changes its token; another account is another client. Later tasks add the API group properties.
- [x] `MastodonHttp` (internal): builds absolute URIs from `BaseUri` and a path; adds `Authorization: Bearer` per request (never to `DefaultRequestHeaders`), `User-Agent` and `Accept: application/json`; sends GET, POST, PUT, PATCH and DELETE with a JSON body (through `MastodonJsonContext`), a form body (OAuth only) or multipart (media and profile images); reads the body through the context; reads `Link` and the rate-limit headers on every response, success or not. `QueryBuilder` writes arrays as `types[]=a&types[]=b` and leaves out null parameters. `WireNames` holds the paths and JSON names that differ from the C# names (*Technical details*, *Names and spelling*).
- [x] Errors: `ErrorResponse` reads `{"error", "error_description", "details"}`, each entry of `details` a `ValidationErrorDetail` (`Error`, `Description`; public, beside the exceptions that expose it). Statuses 400, 401, 403, 404, 409, 422, 429 and 5xx map to their exceptions (*Technical details*, *Errors*), any other non-success status to `MastodonApiException`. A body that is not the expected JSON is a `MastodonResponseException` with the status and the first 512 characters of the body. `HttpRequestException`, an `IOException` while reading the body, the request timeout, and any cancellation the caller's token did not ask for (a caller `HttpClient`'s own `Timeout`) become `MastodonConnectionException`; only a cancellation of the caller's token passes through as `OperationCanceledException`. `MastodonException.IsTransient` is true for 5xx, 429 and connection failures.
- [x] Rate limits: `RateLimitStatus(Limit, Remaining, ResetsAt)` from `X-RateLimit-Limit`, `X-RateLimit-Remaining` and `X-RateLimit-Reset` (an ISO 8601 timestamp); `MastodonClient.LastRateLimit` holds the latest one, read and written atomically. `MastodonRateLimitException.RetryAfter` is `Retry-After` (seconds or a date) when present, else `ResetsAt` minus the `TimeProvider`'s now, never negative.
- [x] Paging: `Paging(MaxId, MinId, SinceId, Limit)` with `Paging.Latest(limit)`, `Older(maxId)` and `Newer(minId)`. `Page<T>(Items, Next, Previous)`, where `Next` (older) and `Previous` (newer) are `Paging?`, parsed from the `Link` header's `rel="next"` and `rel="prev"` query strings and null when the header has no such link, so the opaque IDs that favorites, bookmarks, blocks and the like page by work. `MastodonId.Compare` orders two IDs: numeric IDs by length, then ordinal; anything else (GoToSocial's ULIDs, Pleroma's flake IDs) ordinal.
- [x] `Pagination.FetchNewerAsync<T>(Func<Paging, CancellationToken, Task<Page<T>>> fetch, string newestKnownId, int maxItems, CancellationToken)` walks `min_id` pages forward through `Previous` until a page is empty or `maxItems` is reached, and returns a `GapFill<T>(Items, Complete)`: items oldest first, `Complete` false when it stopped at `maxItems`. `Pagination.EnumerateAsync<T>` walks `Next` pages as an `IAsyncEnumerable<T>`.
- [x] `MastodonJsonContext`: public, source-generated, with `PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower`, so PascalCase C# properties meet Mastodon's snake_case JSON without an attribute each (*Development approach*, *Names*); `AllowReadingFromString` for numbers, unknown members ignored. `OpenEnumConverter<T>` serves the string-backed value types (*Technical details*, *Models*). `UnixTimeConverter` reads and writes Unix seconds as `DateTimeOffset?`, and `UnixTimeNeverConverter`, in its own file, reads 0 as null ("never"), for OAuth's `created_at` and `client_secret_expires_at` (Task 5).
- [x] `ServerFeature`, a closed enum with one member for each entry of *Technical details* (*Server features*), all of them now, and `FeatureSupport` (`Supported`, `Unsupported`, `Unknown`), so every later task's doc comments can name the gate their members need (`<see cref="ServerFeature.Collections"/>`). `ServerFeatures.Get`, which answers them, comes with detection at Task 6. A gated feature a later task finds that the table lacks is added to the enum and the table then.
- [x] `FakeHttpHandler` (tests): routes by method and URI (host included, for detection) to a status, headers and a fixture body; records each request (method, URI, headers, body text); can delay, redirect or throw. `Fixture.Read("mastodon/status.json")` reads `Fixtures/`, copied to the output. `CapturingLoggerProvider` keeps every log line.
- [x] Tests: each status code's exception and fields, 400 included; 422 details; a C# property such as `SpoilerText` written as `spoiler_text`; `Retry-After` in seconds and as a date, and the delay from `X-RateLimit-Reset` with `FakeTimeProvider`; the request timeout, a caller `HttpClient` with a 50 ms `Timeout` against a delaying handler (a `MastodonConnectionException`), and the caller's own cancellation (an `OperationCanceledException`); a malformed body; the bearer header on each request and not on the shared `HttpClient`; the token absent from captured logs and exception messages; `Link` headers with one, two and no relations and with extra parameters; `FetchNewerAsync` across three pages, with an empty first page, and stopping at `maxItems`; `MastodonId.Compare` for numeric, ULID and mixed IDs; `UnixTimeConverter` with a time, with 0 (null in the "never" variant) and with `null`; 20 parallel requests on one client.
- As built: internal wire types (the error body now, the wrappers of later tasks) live in an internal `Json/InternalJsonContext`, with the public context's options, because the source generator makes every registered type's property public and an internal type there does not compile; `MastodonJsonContext` registers `ValidationErrorDetail` until Task 4 adds the models. The open enums implement an internal `Json/IOpenEnum<TSelf>`, which `OpenEnumConverter<T>` reads through. An error body that is not JSON (a proxy's HTML page) still maps to its status's exception, with `Error` null; `MastodonResponseException` keeps the body's first 512 characters in `BodyExcerpt`, out of its `Message`. `RateLimitStatus.ResetsAt` is null when the reset header does not parse, and `MastodonRateLimitException.RetryAfter` is null when neither header came. `MastodonId.Comparer` sorts by `Compare`. `WireNames` holds the British spellings this repository's American-English check lets through (`favourited`, `favourited_by`, `favourites_count`, `unfavourite`); the bare British word and its plural (a path segment, a notification type, the favorites path) are refused by that check, so the task that first needs them decides how they are written (an exception for `WireNames.cs` in the check, for example). RCS1194 (the standard exception constructors) is off in `.editorconfig`, and RS0041 in the csproj, for the generator's nullable-oblivious properties.

### Task 4: The core models

#### Files
- Create: `src/MastoSharp/Models/`: `Account.cs`, `AccountField.cs`, `AccountRole.cs`, `CustomEmoji.cs`, `Status.cs`, `StatusVisibility.cs`, `StatusMention.cs`, `StatusApplication.cs`, `Tag.cs`, `TagHistory.cs`, `MediaAttachment.cs`, `MediaType.cs`, `MediaFocus.cs`, `MediaMeta.cs`, `Poll.cs`, `PollOption.cs`, `PreviewCard.cs`, `Quote.cs`, `QuoteState.cs`, `QuoteApproval.cs`, `QuoteApprovalPolicy.cs`, `FilterResult.cs`, `Filter.cs`, `FilterKeyword.cs`, `FilterStatus.cs`, `FilterContext.cs`, `FilterAction.cs`
- Create: `src/MastoSharp/Json/QuoteConverter.cs`, `Json/FlexibleDateConverter.cs`
- Create: `tests/MastoSharp.Tests/Fixtures/mastodon/`: `account.json`, `status.json`, `status-reblog.json`, `status-quote.json`, `status-quote-shallow.json`, `status-poll.json`, `status-media.json`, `status-filtered.json`
- Create: `tests/MastoSharp.Tests/Fixtures/gotosocial/status.json`, `Fixtures/akkoma/status.json`, `Fixtures/pleroma/status.json`
- Create: `tests/MastoSharp.Tests/Models/StatusParsingTests.cs`, `Models/AccountParsingTests.cs`, `Models/OpenEnumTests.cs`, `Models/RoundTripTests.cs`

#### Steps
- [x] `Account` and `Status` with every attribute their entity pages list for 5.0, except `Status.tagged_collections`, which Task 24 adds with the `Collection` type it needs (no forward references). `Status`: `Id`, `Uri`, `Url`, `CreatedAt`, `EditedAt`, `Account`, `Content` (HTML, untrusted), `Text`, `Visibility`, `Sensitive`, `SpoilerText`, `Language`, `MediaAttachments`, `Mentions`, `Tags`, `Emojis`, `Application`, `InReplyToId`, `InReplyToAccountId`, `Reblog`, `Poll`, `Card`, `Quote`, `QuoteApproval`, the counts (quotes included), the viewer's flags (`Favorited`, `Reblogged`, `Muted`, `Bookmarked`, `Pinned`) and `Filtered`. `Account`: every attribute, `ShowMedia`, `ShowMediaReplies` and `ShowFeatured` (4.6) included.
- [x] `Quote`: Mastodon sends either a full quote (`state` and `quoted_status`) or a shallow one (`state` and `quoted_status_id`). `QuoteConverter` reads both into one `Quote` (`State`, `QuotedStatus?`, `QuotedStatusId`), filling `QuotedStatusId` from whichever form came. `QuoteState.IsDisplayable` is true for `accepted`, `blocked_account`, `blocked_domain` and `muted_account` (the last three are shown behind a notice, as Mastodon's own client does); an unknown state is not displayable, as the documentation asks.
- [x] Open enums (`StatusVisibility`, `MediaType`, `QuoteState`, `QuoteApprovalPolicy`, `FilterContext`, `FilterAction`; later tasks add more): each a `readonly record struct` over a `string Value` with static known values (`StatusVisibility.Public`, `.Unlisted`, `.Private`, `.Direct`) and a converter that keeps any other string (Akkoma's `local`, Pleroma's `list`).
- [x] Tolerance: a collection that is missing or `null` reads as empty (an `init` accessor that turns `null` into `[]`); `FlexibleDateConverter` reads full timestamps, date-only values (`last_status_at`) and `null`; unknown members are ignored; `id` is always a string.
- [x] Every model is registered in `MastodonJsonContext`.
- [x] Round-trip, defined once for every later task: a fixture parsed, serialized, parsed again and serialized again gives the same JSON text both times. (Record equality is not the test: it compares the `IReadOnlyList<T>` members by reference.)
- [x] Tests: each Mastodon fixture parses, with every field checked once; a reblog's inner status; both quote forms and an unknown quote state; a poll with votes; media with focus and `meta`; `filtered` with its keyword matches; GoToSocial's ULID IDs and missing optional fields; Akkoma's and Pleroma's `pleroma` objects ignored and their `local` visibility kept; `null` arrays read as empty; every fixture round-trips as defined above.
- As built: the JSON source generator sets every `init` property, passing `null` for one the JSON lacks, which overwrites an initializer; so every non-nullable collection, string and nested object coalesces in its accessor (`{ get; init => field = value ?? []; } = [];`, `?? string.Empty`, `?? new()`), and a missing or `null` string reads as empty. URLs are `string`, not `Uri`: servers send empty and relative values. `FlexibleDateConverter` is a `JsonConverter<DateTimeOffset>` registered context-wide (`Converters` in both contexts' options), so every time goes through it and `null` reads as null into a `DateTimeOffset?`; it also reads Unix seconds (a hashtag's history `day`, a preview card's `published_at`, both Unix timestamps per the documentation) and reads a time without an offset as UTC. The open enums implement `IOpenEnum<T>.FromValue` explicitly, keeping it off the public surface, and return their wire value from `ToString()`. `QuoteApproval` and `FeatureApproval` (4.6, on `Account`) share the open enums `ApprovalAudience` (`public`, `followers`, `following`, `unsupported_policy`) and `ApprovalOutcome` (`automatic`, `manual`, `denied`, `unknown`, `missing`); `PreviewCardType` is open too. `Account.InvalidHandle` (the documentation's 4.7, which shipped as 5.0) is included. `StatusApplication` carries the name and website a status gives; the rest of the `Application` entity comes with Task 5's registration. Viewer flags on `Status` (`Favorited` and the rest) are `bool?`, null without a signed-in user; `Account`'s `Memorial`, `Suspended`, `Limited` and `InvalidHandle`, sent only when true, are `bool`. `coverage.md`'s `Status` line stays unticked for Task 24's `tagged_collections`.

### Task 5: Sign-in

#### Files
- Create: `src/MastoSharp/Auth/MastodonAuthorization.cs`, `Auth/AppRegistrationParameters.cs`, `Auth/AppRegistration.cs`, `Auth/OAuthScopes.cs`, `Auth/AuthorizationOptions.cs`, `Auth/OAuthPrompt.cs`, `Auth/AuthorizationRequest.cs`, `Auth/OAuthToken.cs`, `Auth/AuthorizationServerMetadata.cs`, `Auth/LoopbackRedirectListener.cs`, `Auth/OAuthAuthorizationException.cs`, `Auth/Pkce.cs`
- Create: `src/MastoSharp/Api/AccountsApi.cs` (`VerifyCredentialsAsync` only), `Models/CredentialAccount.cs`, `Models/AccountSource.cs`, `Models/AccountState.cs`, `Models/AccountStateErrorCode.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Accounts`)
- Create: `tests/MastoSharp.Tests/Auth/MastodonAuthorizationTests.cs`, `Auth/LoopbackRedirectListenerTests.cs`, `Auth/PkceTests.cs`
- Create: fixtures `mastodon/app.json` (with `client_secret_expires_at` 0), `mastodon/app-expiring.json`, `mastodon/token.json` (with `created_at` in Unix seconds), `mastodon/oauth-authorization-server.json`, `mastodon/oauth-authorization-server-no-pkce.json`, `mastodon/credential-account.json`, `mastodon/credential-account-pending.json` (5.0, with `state`), `mastodon/oauth-error.json`

#### Steps
- [x] `MastodonAuthorization(MastodonClientOptions? options = null)`, stateless and thread-safe, over the caller's `HttpClient` or `DefaultHttpClient` (Task 3):
  - `RegisterAppAsync(Uri baseUri, AppRegistrationParameters, CancellationToken)` returns an `AppRegistration` (`ClientId`, `ClientSecret`, `ClientSecretExpiresAt`, `RedirectUris`, `Scopes`). The redirect URIs go as one newline-separated `redirect_uris` value, which every server accepts. `ClientSecretExpiresAt` is read in Unix seconds, and 0 ("never") reads as null.
  - `GetServerMetadataAsync(Uri baseUri, CancellationToken)` returns the `AuthorizationServerMetadata` from `/.well-known/oauth-authorization-server`, or null when the server has none (Mastodon before 4.3, and other servers). It is kept for two reasons: on Mastodon 4.3 and later, the metadata names the authorize and token endpoints and the scopes the server supports, and its `code_challenge_methods_supported` says whether the server takes PKCE with S256, which the request below honors.
  - `CreateAuthorizationRequest(Uri baseUri, AppRegistration app, Uri redirectUri, OAuthScopes scopes, AuthorizationServerMetadata? metadata = null, AuthorizationOptions? options = null)` returns an `AuthorizationRequest` (`Url`, `State`, `CodeVerifier?`, `RedirectUri`, `TokenEndpoint`). `AuthorizationOptions`: `ForceLogin` (`force_login=true`, which every server knows), `Prompt` (an `OAuthPrompt` open enum: `Create`, to send the user to the server's sign-up form instead of its sign-in form, and `Login`; Mastodon 5.0, `ServerFeature.OAuthSignUp`, and the metadata's `prompt_values_supported` lists what the server takes), `InviteCode` (with `Create`: the last segment of an invite link, `https://example.com/invite/<code>`), `Language`. A sign-up through OAuth ends like a sign-in, with a code to exchange; the account may then still wait for e-mail confirmation or approval, which `CredentialAccount.State` tells. The endpoints come from the metadata when given, else `/oauth/authorize` and `/oauth/token`. PKCE: when metadata is given and its `code_challenge_methods_supported` lacks `S256`, no challenge is sent and `CodeVerifier` is null; otherwise an S256 challenge is sent (a server without PKCE ignores it).
  - `ExchangeCodeAsync(AppRegistration app, AuthorizationRequest request, string code, CancellationToken)` returns an `OAuthToken` (`AccessToken`, `TokenType`, `Scope`, `CreatedAt` in Unix seconds), posting `code_verifier` with the code when the request has one.
  - `GetAppTokenAsync(Uri baseUri, AppRegistration app, OAuthScopes scopes, CancellationToken)`: the `client_credentials` grant, an `OAuthToken` that acts as the app, not a user (what the older registration of Task 16 needs, and what some servers ask for on public endpoints).
  - `RevokeTokenAsync(Uri baseUri, AppRegistration app, string token, CancellationToken)`.
  - `ParseCode(string pasted)`: accepts a bare code or a pasted redirect URL and returns its `code` parameter; an `error` parameter there throws `OAuthAuthorizationException`.
- [x] `OAuthScopes`: an immutable set, with the scopes as constants (`Read`, `Write`, `Follow`, `Push`, `Profile`, and the granular ones such as `read:statuses`); `ToString()` is space-separated.
- [x] `Pkce` makes a 64-character verifier from `RandomNumberGenerator` and its base64url SHA-256 challenge. `State` is 32 random bytes, base64url. The live suite at Task 32 confirms GoToSocial accepts the challenge.
- [x] `AuthorizationRequest.OutOfBandRedirectUri` is `urn:ietf:wg:oauth:2.0:oob`: the server shows the code for the user to copy, and the caller passes what the user pastes to `ParseCode`. A caller that wants both ways registers the loopback URI and the out-of-band URI in one app.
- [x] `LoopbackRedirectListener`, `IAsyncDisposable`: `Start(string path = "/callback")` binds a `TcpListener` to `IPAddress.Loopback` on port 0 (no URL reservation, no admin rights, the same on every platform) and exposes `RedirectUri` (`http://127.0.0.1:<port>/callback`). `WaitForCodeAsync(string expectedState, CancellationToken)` accepts connections and handles each one concurrently, with a 10-second limit on reading its request line and headers, because browsers open idle speculative connections that never send anything. It answers anything but a GET to its path with 404, checks `state`, answers the redirect with the caller's `SuccessHtml` or `ErrorHtml` and returns the code; `error=access_denied` or a state that does not match throws `OAuthAuthorizationException`. The default pages are small UTF-8 documents with `<html lang="en">`, a `<title>` and an `<h1>` that says what happened, so a screen reader announces them. The registered redirect URI includes the port, so the caller registers the app after `Start`; an app per sign-in is cheap.
- [x] `AccountsApi.VerifyCredentialsAsync(bool allowNonfunctional = false)` returns a `CredentialAccount` (a `sealed record` deriving from `Account`, as the documentation's entity extends it, adding `Source`, `Role` and, on Mastodon 5.0, `State`; `Account` is therefore the one model left unsealed); `MastodonClient.Accounts`. With `allowNonfunctional` (`allow_nonfunctional`, 5.0, sent only when true), an account that is not yet confirmed or approved is returned instead of refused, and its `State` (`AccountState`: `Functional`, `Confirmed`, `Approved`, `Error`, `ErrorCode`, an `AccountStateErrorCode` open enum: `pending_confirmation`, `pending_approval`, `account_deleted`, `account_suspended`, `memorial`, `login_disabled`, `2fa_required`) says what the user must do; `Error` is the server's own sentence, in the request's language.
- [x] Tests: the registration body; `client_secret_expires_at` 0 read as null and a real expiry read as a time; the authorize URL's parameters, `code_challenge_method=S256`, and the challenge for RFC 7636's example verifier; metadata present (its endpoints used), present without S256 (no challenge, no verifier sent) and absent (404); `prompt=create` with an invite code, `prompt=login`, and `force_login`; the metadata's `prompt_values_supported`; the app token request (`grant_type=client_credentials`); `verify_credentials` with and without `allow_nonfunctional`, and a pending account's `State`; the token request (form, `grant_type=authorization_code`, `code_verifier`) and its `created_at`; revoke; `ParseCode` with a bare code, a URL, surrounding whitespace and an error URL; the listener with a real `HttpClient` request to `RedirectUri` (code returned, success page served), with an idle connection opened first that sends nothing (the real request still succeeds at once), a wrong state, `access_denied`, a stray `/favicon.ico` request first, and cancellation; the default pages' `lang`, title and heading; the code, verifier, secret and token absent from captured logs and from every auth type's `ToString()`.
- As built: `Role` (the whole entity, for `CredentialAccount.Role`) is in `Models/`, not `Admin/`, since Task 5 needs it first; Task 27 uses it. The two endpoints the coverage left to this task are covered: `MastodonAuthorization.VerifyAppAsync` (`apps/verify_credentials`, returning `ApplicationInfo`, the plain `Application` entity) and `GetUserInfoAsync` (`/oauth/userinfo`, returning `OAuthUserInfo`), each taking the token, with `ServerFeature.OAuthUserInfo` (4.4.0) added for the second. `CreateAuthorizationRequest` and `ParseCode` are static: neither sends anything. `OAuthScopes` is a sealed class (an `IReadOnlyCollection<string>` with order-insensitive equality and `Parse`); it has no constants yet for the two granular favorites scopes, whose wire strings hold the British word this repository's spelling check refuses, so the task that settles how `WireNames` holds that word (Task 9, for the favorite path) adds them. `RegisterAppAsync` fills `Scopes` and `RedirectUris` from the parameters when the server lists neither (before Mastodon 4.3); the deprecated `redirect_uri` string is not exposed. Redirect URIs go on the wire as the caller wrote them (`Uri.OriginalString`). `GetServerMetadataAsync` answers null for a 404, a 410 or a body that is not the metadata. Form bodies come from `QueryBuilder.ToFormContent`, so their names come from the same naming policy. `AppRegistration`, `OAuthToken` and `AuthorizationRequest` leave their secrets out of `ToString()` (a custom `PrintMembers`), and `AuthorizationRequest` is in `MastodonJsonContext` so an app can keep it while the user is in the browser. `LoopbackRedirectListener` takes `MastodonClientOptions` for its logger and clock, and answers a refused or invalid redirect with 400 and `ErrorHtml`. `OAuthAuthorizationException` carries `Error`, `ErrorDescription` and `IsAccessDenied`.

### Task 6: Server detection, the instance and custom emoji

#### Files
- Create: `src/MastoSharp/Servers/ServerDetector.cs`, `Servers/ServerInfo.cs`, `Servers/ServerSoftware.cs`, `Servers/ServerVersion.cs`, `Servers/NodeInfo.cs`, `Servers/NodeInfoSoftware.cs`, `Servers/NodeInfoLinks.cs`, `Servers/NodeInfoLink.cs`, `Servers/HostMeta.cs`, `Servers/WebFingerResult.cs`, `Servers/WebFingerLink.cs`, `Servers/ServerFeatures.cs`, `Servers/MastodonApiNotSupportedException.cs`
- Create: `src/MastoSharp/Api/InstanceApi.cs`; `Models/Instance.cs` with its parts `InstanceConfiguration.cs`, `InstanceStatusesConfiguration.cs`, `InstanceUrls.cs`, `InstanceApiVersions.cs`, `InstanceThumbnail.cs`, `InstanceRule.cs` and one file for each other object the entity holds; `Models/LegacyInstance.cs`, `Models/TranslationLanguage.cs`, `Models/StatusContentType.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Instance`, `Server`), `src/MastoSharp/MastodonClientOptions.cs` (`Server`)
- Create: `tests/MastoSharp.Tests/Servers/ServerDetectorTests.cs`, `Servers/SplitDomainTests.cs`, `Servers/ServerVersionTests.cs`, `Servers/ServerFeaturesTests.cs`, `Api/InstanceApiTests.cs`
- Create: fixtures `nodeinfo-links.json` and `nodeinfo.json` for each of the four servers, `nodeinfo.json` for Friendica, Mitra, Iceshrimp.NET, Sharkey, Pixelfed, Fedibird and Misskey (each under its own folder), `misskey/` with no instance document (a 404), `mastodon/nodeinfo-glitch.json`, `mastodon/nodeinfo-hometown.json`, `mastodon/nodeinfo-links-split.json` (on `example.com`, linking to `social.example.com`), `mastodon/host-meta.xml`, `mastodon/webfinger.json`, `mastodon/instance-v2.json`, `gotosocial/instance-v2.json` (with its `source_url`), `gotosocial/instance-v1.json`, `akkoma/instance-v1.json` (with `pleroma.metadata.post_formats`), `pleroma/instance-v1.json`, `mastodon/instance-v2-glitch.json` (with `configuration.statuses.supported_mime_types`), `mastodon/custom-emojis.json`, `mastodon/rules.json`, `mastodon/translation-languages.json`

#### Steps
- [x] `ServerVersion`: `Major`, `Minor`, `Patch`, `Prerelease?`, `CommitsSinceRelease?`, `Build?`. `TryParse` reads every format in *Technical details* (*Server detection*). A git-describe suffix (`-<n>-g<sha>`, optionally followed by `-<branch>`, as in Akkoma's `3.15.2-12-gabc1234-develop`) is not a prerelease: `n` goes in `CommitsSinceRelease` and the hash and branch in `Build`, so such a build sorts at or above its release. A SemVer label (`-beta.1`, `-nightly.2026-05-01`) is a `Prerelease` and sorts below its release. `ToString()` writes the parsed parts back. `IsAtLeast(major, minor, patch)` compares only the three numbers, ignoring the prerelease, the commit count and the build, so a 4.5.0 beta counts as 4.5.0 for feature gates.
- [x] `ServerDetector(MastodonClientOptions? options = null)`, stateless and thread-safe, over the caller's `HttpClient` or `DefaultHttpClient`. `DetectAsync(string address, CancellationToken)` takes what the user typed (a domain, a URL, or a handle such as `@alice@example.com` or `alice@example.com`) and returns a `ServerInfo`: `Software`, `SoftwareName` as reported, `Version?`, `RawVersion`, `MastodonApiVersion?`, `ApiBaseUri` (the host that serves the API, for `MastodonClient` and `MastodonAuthorization`), `AccountDomain` (the domain in the server's handles, from the instance document's `domain`, which can differ from the API host) and `Instance?`. The steps, in order, are in *Technical details* (*Server detection*). Redirects are followed, and the final URI of each response is what counts. A failed step falls through to the next. When nodeinfo names the software but no instance document answers (Misskey, or anything else without Mastodon's API), detection throws `MastodonApiNotSupportedException` with `Software` and `RawVersion`, so the caller can say which server it found; it throws `MastodonConnectionException` or the typed HTTP exception only when nothing answers at all.
- [x] `ServerInfo.PostFormats`: the post formats the server accepts (an `IReadOnlyList<StatusContentType>`, an open enum: `text/plain`, `text/markdown`, `text/html`, `text/bbcode`, `text/x.misskeymarkdown`), from the instance document's `configuration.statuses.supported_mime_types` (glitch-soc, GoToSocial and the other servers that send it) or the v1 document's `pleroma.metadata.post_formats` (Akkoma, Pleroma); empty when the server sends neither, which means plain text only.
- [x] Naming the software, in order: the nodeinfo document's `software.name`, read into `ServerSoftware`, an open enum like the models' (*Technical details*, *Models*) with a static for each name in *Technical details* (*Server detection*) and any other name kept as reported, so a server the library does not know yet still has a name; without nodeinfo, the instance document: a `version` with `compatible; Akkoma …` or `compatible; Pleroma …` names those two; a `source_url` naming GoToSocial's repository names GoToSocial, and one naming Mastodon's names Mastodon; otherwise a plain version counts as Mastodon only when the document has `api_versions.mastodon` or the version's major number is 1 or more, and is `ServerSoftware.Unidentified` (an empty name; the type reads a null value as empty, so `default(ServerSoftware)` is the same value) otherwise (so a GoToSocial `0.20.1` with no nodeinfo and no `source_url` is never taken for Mastodon 0.20.1). glitch-soc and Hometown are `Mastodon`, their `+glitch` and `+hometown` labels kept in `Version.Build`; Fedibird reports its own name and is `Fedibird`, a Mastodon fork whose features `ServerFeatures` reads by its Mastodon API version.
- [x] `MastodonClientOptions.Server` (`ServerInfo?`): the server the client talks to, as `ServerDetector` gave it. Members whose request differs between servers read it through `MastodonClient.GetServerAsync`: `MultiplexMode.Auto` (Task 11), the endorse path (Task 16), the reactions and the Akkoma and Pleroma quotes (Tasks 29 and 30). When it is null, the client detects its own server once, on the first call that needs it, and keeps the answer (one detection however many calls race for it; a failed detection is not kept, so the next call tries again). Tests: the given server used with no request; one detection for 20 parallel callers; a failure retried.
- [x] `InstanceApi` (`MastodonClient.Instance`): `GetExtendedDescriptionAsync`, `GetDomainBlocksAsync` (the moderated servers a server publishes), `GetLanguagesAsync`, `GetPeersAsync`, `GetActivityAsync`, `GetTermsOfServiceAsync` and `GetPrivacyPolicyAsync`, each a 404 or 401 where the server keeps it private; `GetAsync` (v2, falling back to v1, mapped into the same `Instance` where the fields exist; `Instance` and its parts carry every attribute the 5.0 entity page lists, `configuration.collections`, `wrapstodon` and `vapid_public_key` included), `GetCustomEmojisAsync`, `GetRulesAsync`, `GetTranslationLanguagesAsync`.
- [x] `ServerFeatures.Get(ServerInfo, ServerFeature)` (the enum is Task 3's), which returns a `FeatureSupport` (`Supported`, `Unsupported`, `Unknown`), with `IsSupported` (true only for `Supported`) for callers that hide what is not known. For Mastodon each feature has a minimum version (through `IsAtLeast`) or API version from the table; for every other server each feature is `Unknown` until Task 31; a software the table does not name is always `Unknown`. `PostFormats` (Markdown and HTML posting) is answered from `ServerInfo.PostFormats`, on every server: `Supported` when it lists more than `text/plain`, `Unsupported` when the server sent a list with only that, `Unknown` when it sent none.
- [x] Tests:
  - versions: every listed format; a git-describe build parsed with its commit count and sorting above its release; a beta and a nightly sorting below their release; `IsAtLeast(4, 5, 0)` true for `4.5.0-beta.1` and `3.15.2-12-gabc1234-develop` passing a 3.15.2 gate;
  - detection: all four servers, glitch-soc and Hometown; Friendica, Mitra, Iceshrimp.NET, Sharkey, Pixelfed and Fedibird by name; an unknown name kept; Misskey (the `MastodonApiNotSupportedException`, naming it); the post formats of glitch-soc, Akkoma and a server that sends none; a missing nodeinfo (the instance v1 fallback); GoToSocial without nodeinfo, by its `source_url` (named GoToSocial) and with no `source_url` either (`Unidentified`, never Mastodon); nodeinfo 2.0 only; a total failure (the exception);
  - split domains: `example.com` whose nodeinfo links to `social.example.com` (`ApiBaseUri` is `https://social.example.com/`, `AccountDomain` is `example.com`); `example.com` redirecting `/.well-known/nodeinfo` to the other host; `example.com` with no nodeinfo but a host-meta naming the other host; a handle `@alice@example.com` resolved through WebFinger; a plain one-host server, where both are the same;
  - the instance v2 and v1 fixtures; Mastodon's feature answers at the boundaries (4.2.x against 4.3.0 for grouped notifications, a 4.3.0 beta counting as 4.3.0, API version 9 against 10 for the profile API).
- As built: Iceshrimp.NET's NodeInfo names it `Iceshrimp.NET` (its `NodeInfoController`), so the known value is `ServerSoftware.IceshrimpNet` with that name, and *Technical details* is corrected; known names match in any letter case (`ServerSoftware.FromName`) and read as the known value, while `SoftwareName` keeps the name as reported. `ServerSoftware` stores an empty name as null, so `Unidentified`, `new("")` and `default` are one value. `ServerVersion` is a positional `sealed record` (`Major`, `Minor`, `Patch`) with `IComparable` and the comparison operators; it also reads two-number versions (`2024.12`, Friendica) and a leading `v`; a git-describe build's `Build` is its `g<hash>[-branch]`, so `ToString()` writes it back unchanged, and a space before build metadata is written back as `+`. `ServerInfo` is in `MastodonJsonContext` (`ServerVersion` through an internal `ServerVersionConverter`), so a caller can keep it for `MastodonClientOptions.Server`; its `ApiBaseUri` is `required`. The NodeInfo, host-meta and WebFinger types are internal, in `InternalJsonContext`; host-meta is read as XML or JSON (Mastodon answers JSON to an `Accept` asking for it), with the detector asking for XML first. `MastodonHttp` gained `GetWithFinalUriAsync` and `GetTextAsync` (absolute URIs, the final URI after redirects, an `Accept` of the caller's). For a handle, WebFinger is tried first and host-meta after it. When no host answers at all, the last failure is rethrown as it is (a `MastodonNotFoundException` when every request was a 404). `MastodonClient` exposes the server as `Server` (null before detection) beside `GetServerAsync`; a caller's cancellation stops only its own wait, and the detection itself runs with no token, bounded by the request timeout. `ServerFeatures`: the API version wins over the version where both are known; only the features of Mastodon 4.5 and later carry one (QuotesWrite 7, AnnualReportGeneration 8, the 4.6.0 ones 10, ImageDescriptions 11, the 5.0 ones 12); the admin groups' minimums come from their documentation pages (accounts and reports 2.9.1, trends, metrics and retention 3.5.0, hashtags 4.2.0, the blocks and allows 4.0.0); the other servers' features (emoji reactions, chats, the bubble timeline, local-only and expiring posts, interaction policies) are `Unsupported` on a Mastodon without a build label and `Unknown` on a labeled one (glitch-soc, Hometown) until Task 31. The instance models: every object in the 5.0 `Instance` entity has its own type (`InstanceUsage`, `InstanceUsageUsers`, `InstanceThumbnailVersions` with `Scale1X` and `Scale2X` for `@1x` and `@2x`, `InstanceVapid` for `configuration.vapid.public_key`, `InstanceAccountsConfiguration`, `InstanceMediaAttachmentsConfiguration`, `InstancePollsConfiguration`, `InstanceTranslationConfiguration`, `InstanceTimelinesAccess` and `InstanceFeedAccess` over a `FeedAccess` open enum, `InstanceCollectionsConfiguration`, `InstanceRegistrations`, `InstanceContact`, `InstanceIcon`, `InstanceRuleTranslation`); the parts that a server before a given version lacks (`Vapid`, `TimelinesAccess`, `Collections`) are nullable, the others coalesce to empty. `Wrapstodon` is an `int?` (a year; numbers are read from strings too). `InstanceStatusesConfiguration.SupportedMimeTypes` holds glitch-soc's and GoToSocial's post formats, and `InstancePleroma` (with `InstancePleromaMetadata`: `PostFormats`, `Features`) is on both `Instance` and `LegacyInstance`. `LegacyInstance` reuses `InstanceConfiguration` for its subset, has `LegacyInstanceUrls` and `LegacyInstanceStats`, and maps into `Instance` (its `uri`, which Akkoma and Pleroma send as an address, read as a host). The instance API also has `GetLegacyAsync` (the v1 document as it is, for the totals and `invites_enabled`), `GetLanguagesAsync` (`InstanceLanguage`, Mastodon 4.0's `/api/v1/instance/languages`), `GetTermsOfServiceAsync(DateOnly? effectiveDate)` for `terms_of_service/:date`, `GetOEmbedAsync` (`OEmbed`) and `IsHealthyAsync` (`/health`: true on success, false on an error status, a `MastodonConnectionException` when nothing answers). `GetAsync` falls back to v1 only on 404 or 410. `TermsOfService` dates are `DateOnly`; `DomainBlock.Severity` is a `DomainBlockSeverity` open enum; `InstanceActivity` reads the week and counts from strings. `TestSupport/ServerRoutes` serves the detection documents in tests, and `Servers/MastodonClientServerTests` covers `GetServerAsync`.

### Task 7: Timelines

#### Files
- Create: `src/MastoSharp/Api/TimelinesApi.cs`, `Api/HomeTimelineParameters.cs`, `Api/PublicTimelineParameters.cs`, `Api/HashtagTimelineParameters.cs`, `Api/AccountStatusesParameters.cs`
- Modify: `src/MastoSharp/Api/AccountsApi.cs` (`GetStatusesAsync`), `src/MastoSharp/MastodonClient.cs` (`Timelines`)
- Create: `tests/MastoSharp.Tests/Api/TimelinesApiTests.cs`, fixtures `mastodon/timeline-home.json`, `mastodon/timeline-public.json`

#### Steps
- [ ] `TimelinesApi` (`MastodonClient.Timelines`); each method takes `Paging?` and returns a `Page<Status>`: `GetHomeAsync(HomeTimelineParameters?)` (`ExcludeDirect`, `ExcludeReblogs`, `ExcludeQuotes`, `ExcludeReplies`: Mastodon 5.0, `ServerFeature.HomeTimelineFilters`, each sent only when true, so older servers see the request they always did); `GetPublicAsync(PublicTimelineParameters)` (`Local`, `Remote`, `OnlyMedia`); `GetHashtagAsync(string tag, HashtagTimelineParameters)` (`Any`, `All`, `None`, `Local`, `Remote`, `OnlyMedia`; the tag without `#`, escaped in the path); `GetListAsync(string listId)`; `GetLinkAsync(Uri url)` (Mastodon 4.3, a trending link's posts); `GetFavoritesAsync`; `GetBookmarksAsync`.
- [ ] Another server's public timeline is an anonymous client on that server: `new MastodonClient(info.ApiBaseUri, null).Timelines.GetPublicAsync(new() { Local = true })`, with `info` from `ServerDetector`. The doc comment says so, and that servers may refuse anonymous timelines (401 or 422), which arrive as the typed exceptions.
- [ ] `AccountsApi.GetStatusesAsync(string accountId, AccountStatusesParameters, Paging?)`: `OnlyMedia`, `ExcludeReplies`, `ExcludeReblogs`, `Pinned`, `Tagged`, `ExcludeDirect` (4.6).
- [ ] Tests: each method's path and query, the home timeline with each filter and with none; a page's `Next` and `Previous` from a `Link` header set in the test, and both null without one; favorites' opaque `max_id`; an anonymous request without `Authorization`; a 422 for an anonymous public timeline.

### Task 8: Notifications, plain and grouped

#### Files
- Create: `src/MastoSharp/Api/NotificationsApi.cs`, `Api/NotificationParameters.cs`, `Api/GroupedNotificationsApi.cs`, `Api/GroupedNotificationParameters.cs`, `Api/ExpandAccounts.cs`
- Create: `src/MastoSharp/Models/Notification.cs`, `NotificationType.cs`, `NotificationGroup.cs`, `GroupedNotificationsResults.cs`, `PartialAccountWithAvatar.cs`, `NotificationFallback.cs`, `UnreadCount.cs`, `Report.cs`, `ReportCategory.cs`, `RelationshipSeveranceEvent.cs`, `AccountWarning.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Notifications`, `GroupedNotifications`)
- Create: `tests/MastoSharp.Tests/Api/NotificationsApiTests.cs`, `Api/GroupedNotificationsApiTests.cs`, fixtures `mastodon/notifications.json` (every type, and one unknown), `mastodon/notifications-grouped.json`, `mastodon/notifications-grouped-partial.json`, `gotosocial/notifications.json`, `akkoma/notification-emoji-reaction.json` (a Unicode emoji), `pleroma/notification-emoji-reaction-custom.json` (a `:shortcode:` with its `emoji_url`), `mastodon/notification-emoji-reaction-fedibird.json` (a fork's `emoji_reaction`)

#### Steps
- [ ] Decision, recorded in `CLAUDE.md` and the README: **both** APIs are covered. Grouped notifications exist only on Mastodon 4.3 and later (`ServerFeature.GroupedNotifications`); GoToSocial, Akkoma and Pleroma have only the plain list. A client on Mastodon 4.3+ uses the grouped API for its notifications view, and the plain one where it needs single notifications (a mentions view, with `types[]=mention`); on other servers it uses the plain one throughout. Streaming delivers plain notifications on every server (Task 11).
- [ ] `NotificationType`: an open enum with every documented type: `mention`, `status`, `reblog`, `follow`, `follow_request`, the favorite type (`NotificationType.Favorite`; on the wire Mastodon spells the word the British way, as in every path, attribute and type name of its API, and a server understands only its own spelling, so the wire string lives in `WireNames` and the C# name is American, as *Names and spelling* says), `poll`, `update`, `admin.sign_up`, `admin.report`, `severed_relationships`, `moderation_warning`, `quote`, `quoted_update`, `added_to_collection`, `collection_update`; and two emoji-reaction types from other servers, with named statics: `NotificationType.PleromaEmojiReaction` (`pleroma:emoji_reaction`, Akkoma and Pleroma) and `NotificationType.EmojiReaction` (`emoji_reaction`, Fedibird and other Mastodon forks). Any other type is kept as it is.
- [ ] `Notification` gains the two fields those servers send with an emoji reaction, both nullable and null on every other notification: `Emoji` (`emoji`: the emoji itself, or a custom emoji's `:shortcode:`) and `EmojiUrl` (`emoji_url`: the custom emoji's image). Reacting, and the reactions on a post, are Task 29's.
- [ ] `Report` (the entity an `admin.report` notification carries, and what Task 20 creates) with its `Category`, a `ReportCategory` open enum (`spam`, `legal`, `violation`, `other`).
- [ ] `NotificationsApi` (`MastodonClient.Notifications`): `GetAsync(NotificationParameters, Paging?)` returns a `Page<Notification>` (`Types`, `ExcludeTypes`, `AccountId`, `IncludeFiltered`, `SupportedTypes`); `GetAsync(string id)`; `DismissAsync(id)`; `ClearAsync`; `GetUnreadCountAsync(int? limit)` (4.3).
- [ ] `GroupedNotificationsApi` (`MastodonClient.GroupedNotifications`): `GetAsync(GroupedNotificationParameters, Paging?)` returns `GroupedNotificationsResults` (`Accounts`, `PartialAccounts`, `Statuses`, `NotificationGroups`, and `Next` and `Previous` from the `Link` header); parameters `Types`, `ExcludeTypes`, `GroupedTypes`, `AccountId`, `ExpandAccounts` (`Full` or `PartialAvatars`), `IncludeFiltered`, `SupportedTypes`. Also `GetGroupAsync(groupKey)`, `DismissGroupAsync(groupKey)`, `GetGroupAccountsAsync(groupKey)` (returns an `IReadOnlyList<Account>`), `GetUnreadCountAsync`. `GroupedNotificationsResults.FindAccount(id)` and `FindStatus(id)` resolve a group's `SampleAccountIds` and `StatusId` without the caller building its own maps.
- [ ] Tests: queries with arrays; every type parses and the unknown one survives; each emoji-reaction fixture parses to its named type with its `Status`, `Emoji` and (for the custom one) `EmojiUrl`, and a Mastodon notification has both fields null; `fallback` read; an `admin.report` notification's report and category; grouped results with full and with partial accounts; the lookups; the dismiss paths; unread counts.

### Task 9: Posting, the everyday status actions and threads

#### Files
- Create: `src/MastoSharp/Api/StatusesApi.cs`, `Api/PostStatusParameters.cs`, `Api/PollParameters.cs`
- Create: `src/MastoSharp/Models/ScheduledStatus.cs`, `Models/ScheduledStatusParams.cs`, `Models/StatusContext.cs`, `Models/AsyncRefresh.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Statuses`)
- Create: `tests/MastoSharp.Tests/Api/StatusesApiTests.cs`, fixtures `mastodon/status-posted.json`, `mastodon/scheduled-status.json`, `mastodon/accounts-list.json`, `mastodon/context.json`, `mastodon/error-422-status.json`

#### Steps
- [ ] `StatusesApi` (`MastodonClient.Statuses`):
  - `GetAsync(id)`; `GetManyAsync(IReadOnlyList<string> ids)` (4.3);
  - `PostAsync(PostStatusParameters)` returns the `Status`; `ScheduleAsync(PostStatusParameters, DateTimeOffset at)` returns a `ScheduledStatus` (two methods, because the server answers with two types);
  - `DeleteAsync(id, bool deleteMedia = false)` returns the deleted `Status`, with its source text for "delete and redraft";
  - `ReblogAsync(id, StatusVisibility? visibility)`, `UnreblogAsync`, `FavoriteAsync`, `UnfavoriteAsync`, `BookmarkAsync`, `UnbookmarkAsync`, each returning the `Status`;
  - `GetRebloggedByAsync(id, Paging?)` and `GetFavoritedByAsync(id, Paging?)` return a `Page<Account>`;
  - `GetContextAsync(id)` returns a `StatusContext` (`Ancestors`, `Descendants`, and `AsyncRefresh?` from Mastodon 4.5's `Mastodon-Async-Refresh` header: `Id`, `RetryAfter` and `ResultCount`, saying when asking again may bring more remote replies), for a thread view.
- [ ] `PostStatusParameters`: `Text`, `MediaIds`, `Poll` (`PollParameters`: `Options`, `ExpiresIn`, `Multiple`, `HideTotals`), `InReplyToId`, `Sensitive`, `SpoilerText`, `Visibility`, `Language`, `QuotedStatusId` and `QuoteApprovalPolicy` (4.5), `ContentType` (a `StatusContentType`, Task 6: Markdown or HTML instead of plain text, on servers whose `ServerInfo.PostFormats` lists it, `ServerFeature.PostFormats`; null sends nothing, so the server's default applies), `IdempotencyKey`. The body is JSON. Checked before sending: text, media or a poll is required, and media and a poll exclude each other (`ArgumentException`).
- [ ] `Idempotency-Key`: the given key, or a new GUID per call. A caller that retries a post after a connection failure passes the same key, so the server does not post twice; the doc comment says so.
- [ ] Tests: the JSON body for a plain post, a reply with a content warning, a poll, media IDs, a quote with a policy, a Markdown post (`content_type`), and a scheduled post; the idempotency header, generated and given; the 422 details for a text that is too long; each action's path and the returned status's flags; delete with `delete_media`; the context's ancestors and descendants, with the async-refresh header present and absent.

### Task 10: Media upload

#### Files
- Create: `src/MastoSharp/Api/MediaApi.cs`, `Api/MediaUpload.cs`, `Api/FileUpload.cs`, `Api/MediaUploadOptions.cs`, `Http/ProgressStreamContent.cs` (internal), `MediaProcessingTimeoutException.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Media`), `src/MastoSharp/MastodonClientOptions.cs` (`RequireMediaDescriptions`)
- Create: `tests/MastoSharp.Tests/Api/MediaApiTests.cs`, fixtures `mastodon/media-processed.json`, `mastodon/media-processing.json`

#### Steps
- [ ] `MediaApi`: `UploadAsync(MediaUpload, MediaUploadOptions?, CancellationToken)` returns the `MediaAttachment`, where `MediaUpload` is `Stream Content`, `FileName`, `ContentType`, `Description?`, `Focus?` (`MediaFocus(X, Y)`, each from −1 to 1) and `Thumbnail?` (a `FileUpload`: `Stream Content`, `FileName`, `ContentType`, the type Task 17 uses for avatars and headers too); `GetAsync(id)`; `UpdateAsync(id, description, focus, thumbnail)` for media not yet attached to a post.
- [ ] Upload is `POST /api/v2/media`, multipart, under `UploadTimeout`. 200 means ready; 202 means processing, and the client polls `GET /api/v1/media/:id` (206 while processing) every `MediaUploadOptions.PollInterval` (1 s, rising to 5 s) until 200 or `ProcessingTimeout` (default 5 min), then throws `MediaProcessingTimeoutException` with the media ID, so the caller may keep polling with `GetAsync`. `WaitForProcessing = false` returns the 202 attachment at once.
- [ ] `MediaUploadOptions.Progress` (`IProgress<long>`, bytes sent) through `ProgressStreamContent`. The stream stays the caller's; the client never disposes it.
- [ ] `MastodonClientOptions.RequireMediaDescriptions` (default false), set once for the client: when true, an upload whose `Description` is null or white space throws `ArgumentException` (naming the parameter, `Description`) before a byte is sent, whatever the media type, since a description serves a blind reader of an image and a deaf one of a video or an audio clip alike. `MediaApi.UpdateAsync` and Task 15's `MediaAttributes` honor it the same way, so a description cannot be cleared afterwards either. The doc comment says it is a safety net: an application should ask for the description in its own interface, in the user's language, before it uploads, and use the option only to make sure nothing slips through.
- [ ] Media already attached to a post is edited through the status edit endpoint's media attributes, as Mastodon requires; Task 15 adds that. The doc comment on `UpdateAsync` says so in words.
- [ ] Tests: the multipart parts (file, description, focus as `x,y` in the invariant culture, thumbnail); 200; 202, then 206 twice, then 200, with `FakeTimeProvider`; the processing timeout; cancellation while polling; progress reported up to the stream's length; `RequireMediaDescriptions` refusing an empty and a white-space description with no request sent, letting a described upload through, and doing nothing when off.

### Task 11: Streaming

#### Files
- Create: `src/MastoSharp/Streaming/StreamingApi.cs`, `StreamingConnection.cs`, `StreamingOptions.cs`, `StreamName.cs`, `MultiplexMode.cs`, `IStreamingTransport.cs`, `IStreamingSession.cs`, `StreamingFrame.cs`, `StreamingConnectException.cs`, `InMemoryStreamingTransport.cs`, and internal `WebSocketStreamingTransport.cs`, `StreamMessageParser.cs`, `ReconnectBackoff.cs`
- Create: `src/MastoSharp/Streaming/StreamEvent.cs`, `StatusEvent.cs`, `StatusEditEvent.cs`, `DeleteEvent.cs`, `NotificationEvent.cs`, `ConversationEvent.cs`, `FiltersChangedEvent.cs`, `NotificationsMergedEvent.cs`, `ConnectedEvent.cs`, `DisconnectedEvent.cs`, `StreamErrorEvent.cs`, `EventsDroppedEvent.cs`, `UnknownStreamEvent.cs`
- Create: `src/MastoSharp/Models/Conversation.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Streaming`)
- Create: `tests/MastoSharp.Tests/TestSupport/LoopbackWebSocketServer.cs`, `Streaming/StreamMessageParserTests.cs`, `Streaming/StreamingConnectionTests.cs`, `Streaming/InMemoryStreamingTransportTests.cs`, `Streaming/ReconnectBackoffTests.cs`, `Streaming/LoopbackWebSocketTests.cs`
- Create: fixtures `mastodon/stream-update.json`, `stream-status-update.json`, `stream-delete.json`, `stream-notification.json`, `stream-conversation.json`, `stream-filters-changed.json`, `stream-notifications-merged.json`, `stream-error.json`, `stream-unknown.json`
- Modify: `tests/MastoSharp.Tests/MastoSharp.Tests.csproj` (the `Microsoft.AspNetCore.App` framework reference)

#### Steps
- [ ] `StreamName`: `User`, `UserNotification`, `Public`, `PublicLocal`, `PublicRemote`, `Direct`, `Hashtag(tag)`, `HashtagLocal(tag)`, `List(listId)`; equal by value.
- [ ] `StreamingApi.ConnectAsync(StreamingOptions? options, CancellationToken)` returns a `StreamingConnection`. The URL is the instance's `configuration.urls.streaming` (v2) or `urls.streaming_api` (v1) when the caller passes the `Instance` in the options, else the client's `BaseUri` host, with `/api/v1/streaming`. The token goes in the `Sec-WebSocket-Protocol` header; `StreamingOptions.TokenInQuery` sends it as `access_token` in the query instead, for a server or proxy that drops the header. `ClientWebSocketOptions.CollectHttpResponseDetails` is on, so a failed handshake's status (`ClientWebSocket.HttpStatusCode`) can be read.
- [ ] `StreamingConnection`, `IAsyncDisposable`: `SubscribeAsync(StreamName)`, `UnsubscribeAsync(StreamName)`, `Subscriptions`, and `ReadEventsAsync(CancellationToken)`, which returns an `IAsyncEnumerable<StreamEvent>`, one reader at a time (a second throws `InvalidOperationException`).
- [ ] Back-pressure: events go through a bounded channel (`StreamingOptions.BufferSize`, default 1000) that drops the oldest event when full. The channel's item-dropped callback only adds to a dropped counter (`Interlocked`); before yielding each event, the reader takes the counter (resetting it to 0) and, when it is above 0, yields one `EventsDroppedEvent` with that count first. The notice never takes a slot in the channel, so it never pushes out another event, and a burst of drops gives one notice.
- [ ] `MultiplexMode`: `Auto` (the default), `Multiplexed` (one socket, `{"type":"subscribe","stream":…}` messages) or `PerStream` (one socket per subscription, `?stream=…`). `Auto` asks `ServerFeatures` for `StreamingMultiplex` on the client's server (`MastodonClient.GetServerAsync`, Task 6): it opens one socket per stream where the answer is `Unsupported`, and multiplexes where it is `Supported` or `Unknown`, so Task 31's table decides for the other servers. The live suite at Task 32 confirms GoToSocial's subscribe messages.
- [ ] Events: a message's `event` and its `payload` (JSON inside a string) become `StatusEvent` (`update`), `StatusEditEvent` (`status.update`), `DeleteEvent` (`delete`, the ID), `NotificationEvent`, `ConversationEvent`, `FiltersChangedEvent`, `NotificationsMergedEvent` (4.3: grouped notifications need fetching again), `StreamErrorEvent` (a server's `{"error", "status"}` message, such as an unknown stream), or `UnknownStreamEvent` (the event name and the raw payload, for any event the library does not know; the announcement events land here until Task 25 types them). Each carries `Streams`, the stream names the message gives. A payload that does not parse becomes an `UnknownStreamEvent` and a log warning, never an exception.
- [ ] Reconnection: when the socket drops or a connect fails, the reader receives `DisconnectedEvent` (`Exception?`, `RetryIn`); after `ReconnectBackoff`'s delay (1 s, doubling up to `StreamingOptions.MaxReconnectDelay`, default 60 s, with ±20% jitter, reset once a connection has lasted 60 s) the connection opens a socket, sends every subscription again, and yields `ConnectedEvent` (`IsReconnect`, `DisconnectedAt`, `LastEventAt`). A 401 handshake ends the enumeration with `MastodonUnauthorizedException`; any other handshake failure retries. `StreamingOptions.KeepAliveInterval` and `KeepAliveTimeout` (30 s each by default) go to `ClientWebSocketOptions`, so a silently dead connection fails within a minute.
- [ ] Every event type is a public `sealed record` (deriving from the public abstract record `StreamEvent`) with a public constructor taking all its values, so a caller can build any of them in its own tests: `StatusEvent`, `StatusEditEvent`, `DeleteEvent`, `NotificationEvent`, `ConversationEvent`, `FiltersChangedEvent`, `NotificationsMergedEvent`, `ConnectedEvent`, `DisconnectedEvent`, `StreamErrorEvent`, `EventsDroppedEvent`, `UnknownStreamEvent`.
- [ ] The transport is a public test seam. `IStreamingTransport.ConnectAsync(Uri url, IReadOnlyList<string> subprotocols, CancellationToken)` returns an `IStreamingSession` (`IAsyncDisposable`: `SendTextAsync(string)`, and `ReceiveAsync`, which returns the next `StreamingFrame`, or null when the socket closed); a `StreamingFrame` is one sealed class (no subclasses or nested types, *Development approach*) holding either a wire message the connection parses (`StreamingFrame.FromText(string)`, `Text` set) or an event the connection passes to the reader as it is (`StreamingFrame.FromEvent(StreamEvent)`, `Event` set). A failed connect throws `StreamingConnectException` with the handshake's status code (401 ends the enumeration, as above). `StreamingOptions.Transport` takes one; null means the internal `WebSocketStreamingTransport` over `ClientWebSocket`. The package ships `InMemoryStreamingTransport` for callers' tests: `Enqueue(StreamEvent)` and `EnqueueMessage(string json)` feed the open session, `Disconnect(Exception?)` drops it (so the connection's own `DisconnectedEvent`, backoff and `ConnectedEvent` follow), `FailNextConnect(int statusCode)` refuses the next handshake, and `SentMessages` lists the subscribe and unsubscribe messages the connection sent. The library's own streaming tests use it too, in place of a private fake.
- [ ] Gap filling stays with the caller, which knows its views: on a `ConnectedEvent` with `IsReconnect`, or an `EventsDroppedEvent`, it calls `Pagination.FetchNewerAsync` from the newest item of each view. The doc comments say so.
- [ ] Tests with `InMemoryStreamingTransport`, `FakeTimeProvider` and a seeded `Random`: one event of every type, built by the test through its public constructor, enqueued and read back through `ReadEventsAsync` unchanged and in order (`InMemoryStreamingTransportTests`, written as a consumer would write it, using only public members); every event fixture through `EnqueueMessage`; an unparseable payload; subscribe and unsubscribe messages; one socket per stream; the order of events around a reconnect; the backoff sequence and its reset; 401 ending the enumeration; a full buffer giving exactly one `EventsDroppedEvent` with the right count, followed by the newest events in order; dispose during a read; the token absent from logs.
- [ ] Tests with `LoopbackWebSocketServer` (Kestrel on `127.0.0.1`, port 0): a real handshake, where the subprotocol header carries the token, a subscribe message arrives and an `update` comes back as a `StatusEvent`; a handshake answered with 401, ending the enumeration with `MastodonUnauthorizedException`; and an endpoint that accepts the socket and then never reads or answers pings, with `KeepAliveInterval` and `KeepAliveTimeout` of 1 s, yielding a `DisconnectedEvent` within a few seconds.

### Task 12: The sample and the usage guide

#### Files
- Modify: `samples/MastoSharp.Samples.Cli/Program.cs`, `samples/README.md`
- Modify: `README.md` (*Usage*)
- Create: `tests/MastoSharp.Tests/ReadmeExampleTests.cs`

#### Steps
- [ ] The sample, with plain line output:
  - `detect <address>` prints the `ServerInfo`, including the API base URI and the account domain;
  - `signin <address>` detects the server, registers an app, starts the loopback listener, prints the authorization URL and opens it in the default browser, waits for the code, and prints the token once, with a warning to keep it secret; `signin <address> --oob` reads a pasted out-of-band code instead;
  - `home <address> <token>` prints the newest 20 home posts (author, time, text with tags stripped crudely, for display only), and `thread <address> <token> <status id>` prints a post's ancestors and replies;
  - `stream <address> <token>` prints user-stream events, disconnects and reconnects included, until Ctrl+C;
  - `--self-test` parses a few embedded JSON strings and exits, so CI runs the AOT build without a server.
- [ ] `README.md` *Usage*: detecting the server from a handle and asking `ServerFeatures`; sign-in with the loopback listener and with an out-of-band code; reading a timeline and its next page, and a thread; posting with an idempotency key and with media; streaming with gap filling on reconnect; errors and rate limits. The examples name no application; where one helps, "a desktop client".
- [ ] `ReadmeExampleTests`, as in `sharp-moji`: each README example is copied by hand into a test that runs it against `FakeHttpHandler` and asserts the output or values the README shows next to it, so a change that breaks an example fails a test, and the README is updated with the test.
- [ ] CI's AOT step runs the sample with `--self-test`; the publish still shows no warning.

### Task 13: ⏸ Checkpoint: a real sign-in

Nothing is published here: the checkpoint tries the core against a real server early, while a problem in sign-in, detection or streaming is still cheap to fix.

#### Steps
- [ ] plan-exec stops here. The maintainer, against a real server (a personal or test account), in order:
  1. detects it: `dotnet run --project samples/MastoSharp.Samples.Cli -- detect <address>`
  2. signs in through the loopback redirect: `dotnet run --project samples/MastoSharp.Samples.Cli -- signin <address>`
  3. signs in again with an out-of-band code: `dotnet run --project samples/MastoSharp.Samples.Cli -- signin <address> --oob`
  4. reads the home timeline: `dotnet run --project samples/MastoSharp.Samples.Cli -- home <address> <token>`
  5. streams it, posting from another client meanwhile: `dotnet run --project samples/MastoSharp.Samples.Cli -- stream <address> <token>`
  6. reports anything that did not work.
- [ ] Each command goes on the clipboard and is shown on one line in inline backticks, one at a time, with the maintainer's address and token filled in where they are known.
- [ ] Anything the checks found becomes a "➕" task before Task 14.

### Task 14: Conversations and markers

#### Files
- Create: `src/MastoSharp/Api/ConversationsApi.cs`, `Api/MarkersApi.cs`, `Models/Marker.cs`, `Models/TimelineMarkers.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Conversations`, `Markers`)
- Create: `tests/MastoSharp.Tests/Api/ConversationsApiTests.cs`, `Api/MarkersApiTests.cs`, fixtures `mastodon/conversations.json`, `mastodon/markers.json`, `mastodon/error-409.json`

#### Steps
- [ ] `ConversationsApi`: `GetAsync(Paging?)` returns a `Page<Conversation>`; `DeleteAsync(id)`; `MarkReadAsync(id)` returns the `Conversation`.
- [ ] `MarkersApi`: `GetAsync(bool home = true, bool notifications = true)` returns `TimelineMarkers` (`Home?`, `Notifications?`, each a `Marker(LastReadId, Version, UpdatedAt)`); `SaveAsync(string? homeLastReadId, string? notificationsLastReadId)` returns the saved `TimelineMarkers`. A 409 (another client saved first) is a `MastodonConflictException`; the doc comment says to read again and retry.
- [ ] Tests: paths and bodies; markers for one or both timelines; the 409.

### Task 15: Status details: edits, translation, quotes, polls and scheduled posts

#### Files
- Modify: `src/MastoSharp/Api/StatusesApi.cs`, `src/MastoSharp/MastodonClient.cs` (`Polls`, `ScheduledStatuses`)
- Create: `src/MastoSharp/Api/EditStatusParameters.cs`, `Api/MediaAttributeParameters.cs`, `Api/PollsApi.cs`, `Api/ScheduledStatusesApi.cs`
- Create: `src/MastoSharp/Models/StatusEdit.cs`, `StatusSource.cs`, `StatusTranslation.cs`
- Create: `tests/MastoSharp.Tests/Api/StatusDetailsTests.cs`, `Api/PollsApiTests.cs`, `Api/ScheduledStatusesApiTests.cs`, fixtures `mastodon/status-history.json`, `status-source.json`, `translation.json`, `poll.json`, `scheduled-statuses.json`

#### Steps
- [ ] `StatusesApi`:
  - `EditAsync(id, EditStatusParameters)` (`Text`, `SpoilerText`, `Sensitive`, `Language`, `MediaIds`, `MediaAttributes` with `Id`, `Description` and `Focus` for attached media, `Poll`, `QuoteApprovalPolicy`, `ContentType`) returns the edited `Status`; `MediaAttributes` honors `MastodonClientOptions.RequireMediaDescriptions` (Task 10);
  - `GetHistoryAsync(id)` returns an `IReadOnlyList<StatusEdit>`; `GetSourceAsync(id)` returns a `StatusSource` (`Text`, `SpoilerText`, and the `ContentType` it was written in on servers that send one, so an edit keeps its Markdown);
  - `TranslateAsync(id, string? language)` returns a `StatusTranslation`;
  - `PinAsync`, `UnpinAsync`, `MuteConversationAsync`, `UnmuteConversationAsync`, each returning the `Status`;
  - `GetQuotesAsync(id, Paging?)` returns a `Page<Status>`; `RevokeQuoteAsync(id, quotingStatusId)`; `SetQuotePolicyAsync(id, QuoteApprovalPolicy)`.
- [ ] `PollsApi`: `GetAsync(id)`; `VoteAsync(id, IReadOnlyList<int> choices)` returns the `Poll`.
- [ ] `ScheduledStatusesApi`: `GetAllAsync(Paging?)`, `GetAsync(id)`, `RescheduleAsync(id, DateTimeOffset)`, `CancelAsync(id)`.
- [ ] Tests: each path and body; an edit with media attributes; a history of three edits; a source with a Markdown content type; a vote with two choices; reschedule and cancel.

### Task 16: Accounts and relationships

#### Files
- Modify: `src/MastoSharp/Api/AccountsApi.cs`
- Create: `src/MastoSharp/Api/FollowParameters.cs`, `Api/AccountSearchParameters.cs`, `Api/RegistrationParameters.cs`
- Create: `src/MastoSharp/Models/Relationship.cs`, `FamiliarFollowers.cs`, `FeaturedTag.cs`, `MastodonList.cs`, `ListRepliesPolicy.cs`
- Create: `tests/MastoSharp.Tests/Api/AccountsApiTests.cs`, fixtures `mastodon/relationships.json` (with `blocked_by` true), `familiar-followers.json`, `featured-tags.json`, `lists.json`

#### Steps
- [ ] `AccountsApi`:
  - `GetAsync(id)`; `GetManyAsync(ids)` (4.3); `LookupAsync(string acct)`; `SearchAsync(string query, AccountSearchParameters)` (`Resolve`, `Following`, `Limit`, `Offset`);
  - `GetFollowersAsync(id, Paging?)` and `GetFollowingAsync(id, Paging?)` return a `Page<Account>`;
  - `GetRelationshipsAsync(ids, bool withSuspended = false)` returns an `IReadOnlyList<Relationship>` (every field, `BlockedBy` and `RequestedBy` included); `GetFamiliarFollowersAsync(ids)`;
  - `FollowAsync(id, FollowParameters)` (`Reblogs`, `Notify`, `Languages`), `UnfollowAsync`, `RemoveFromFollowersAsync`, `BlockAsync`, `UnblockAsync`, `MuteAsync(id, bool notifications = true, TimeSpan? duration = null)`, `UnmuteAsync`, `SetNoteAsync(id, string comment)`, each returning the `Relationship`;
  - `EndorseAsync`, `UnendorseAsync`: `/endorse` on Mastodon 4.4 and later, the older `/pin` before, chosen from the client's server (`MastodonClient.GetServerAsync`, Task 6); where its version says nothing (another server), `/endorse` with a fallback to `/pin` on 404; `GetEndorsementsAsync(id, Paging?)` and `GetMyEndorsementsAsync(Paging?)`;
  - `GetFeaturedTagsAsync(id)`; `GetListsContainingAsync(id)` returns an `IReadOnlyList<MastodonList>`.
  - `RegisterAsync(RegistrationParameters)` (`Username`, `Email`, `Password`, `Agreement`, `Locale`, `Reason`, `DateOfBirth`), called on a client holding an app token (`MastodonAuthorization.GetAppTokenAsync`, Task 5), returns the new user's `OAuthToken`. It is `POST /api/v1/accounts`, which Mastodon 5.0 deprecates in favor of signing up through OAuth (`OAuthPrompt.Create`, Task 5) and which servers may turn off; GoToSocial, Akkoma and Pleroma still use it. Its doc comment says to prefer the OAuth sign-up where `ServerFeature.OAuthSignUp` is supported. Not `[Obsolete]`: for the other servers it is the only way.
- [ ] `MastodonList` is named so it never clashes with `System.Collections.Generic.List<T>` in a caller's code.
- [ ] Tests: each path, query and body; a mute duration in whole seconds; `blocked_by` read; the endorse fallback; the registration body with the app token's bearer header, and a 422 for a taken user name.

### Task 17: The user's own profile and preferences

#### Files
- Modify: `src/MastoSharp/Api/AccountsApi.cs`, `src/MastoSharp/MastodonClient.cs` (`Profile`)
- Create: `src/MastoSharp/Api/UpdateCredentialsParameters.cs`, `Api/ProfileApi.cs`, `Api/UpdateProfileParameters.cs`
- Create: `src/MastoSharp/Models/Profile.cs`, `Models/UserPreferences.cs`
- Create: `tests/MastoSharp.Tests/Api/ProfileTests.cs`, fixtures `mastodon/profile.json`, `mastodon/preferences.json`

#### Steps
- [ ] `AccountsApi.UpdateCredentialsAsync(UpdateCredentialsParameters)` returns the `CredentialAccount`: `DisplayName`, `Note`, `Avatar` and `Header` (`FileUpload`, Task 10), `AvatarDescription` and `HeaderDescription` (4.6.1, API version 11), `Locked`, `Bot`, `Discoverable`, `Indexable`, `HideCollections`, `Fields`, `Privacy`, `Sensitive`, `Language`, `SpoilerField` (`source[spoiler_field]`, 5.0, as its documentation entry describes it), `AttributionDomains`; multipart when an image is given, JSON otherwise; a property left null is not sent.
- [ ] `ProfileApi` (Mastodon 4.6, `ServerFeature.ProfileApi`): `GetAsync` returns a `Profile` (the raw `note` and `fields`, `formatted_note`, `formatted_fields`, `avatar_description`, `header_description`, `attribution_domains`, `show_media`, `show_media_replies`, `show_featured`); `UpdateAsync(UpdateProfileParameters)`. The doc comments say to use `UpdateCredentialsAsync` on servers without it.
- [ ] `AccountsApi.GetPreferencesAsync` returns `UserPreferences` (the default visibility, sensitivity and language; expanding media and content warnings).
- [ ] Tests: the multipart parts with an avatar and fields; JSON without images; nulls left out; the profile fixture; preferences' colon-separated keys (`posting:default:visibility`) read.

### Task 18: Lists

#### Files
- Create: `src/MastoSharp/Api/ListsApi.cs`, `Api/ListParameters.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Lists`)
- Create: `tests/MastoSharp.Tests/Api/ListsApiTests.cs`, fixture `mastodon/list.json`

#### Steps
- [ ] `ListsApi`: `GetAllAsync`, `GetAsync(id)`, `CreateAsync(ListParameters)` (`Title`, `RepliesPolicy` `followed`, `list` or `none`, `Exclusive`), `UpdateAsync(id, ListParameters)`, `DeleteAsync(id)`; `GetAccountsAsync(id, Paging?)` returns a `Page<Account>` (a limit of 0 returns every member, as Mastodon allows); `AddAccountsAsync(id, ids)`, `RemoveAccountsAsync(id, ids)`.
- [ ] Tests: each path and body; `account_ids[]`; the exclusive flag and replies policy read.

### Task 19: Filters v2 and v1

#### Files
- Create: `src/MastoSharp/Api/FiltersApi.cs`, `Api/FilterParameters.cs`, `Api/FilterKeywordParameters.cs`, `Api/LegacyFiltersApi.cs`, `Api/LegacyFilterParameters.cs`, `Models/LegacyFilter.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Filters`, `LegacyFilters`)
- Create: `tests/MastoSharp.Tests/Api/FiltersApiTests.cs`, `Api/LegacyFiltersApiTests.cs`, fixtures `mastodon/filters.json`, `filter-keywords.json`, `filter-statuses.json`, `mastodon/filters-v1.json`, `pleroma/filters-v1.json`

#### Steps
- [ ] `FiltersApi`: `GetAllAsync`, `GetAsync(id)`, `CreateAsync(FilterParameters)` (`Title`, `Context`, `Action` `warn`, `hide` or `blur` (4.4), `ExpiresIn`, `Keywords` with `Keyword` and `WholeWord`), `UpdateAsync(id, FilterParameters)` (keywords added, changed or removed with `_destroy`), `DeleteAsync(id)`; keywords: `GetKeywordsAsync(filterId)`, `AddKeywordAsync`, `GetKeywordAsync(id)`, `UpdateKeywordAsync`, `DeleteKeywordAsync`; statuses: `GetStatusesAsync(filterId)`, `AddStatusAsync(filterId, statusId)`, `GetStatusAsync(id)`, `DeleteStatusAsync(id)`.
- [ ] A `FiltersChangedEvent` on the stream is the cue to call `GetAllAsync` again; the doc comment says so.
- [ ] `LegacyFiltersApi` (`MastodonClient.LegacyFilters`, `/api/v1/filters`), for servers without filters v2 (`ServerFeature.FiltersV2` unsupported: Mastodon before 4.0, and other servers the feature table names): `GetAllAsync`, `GetAsync(id)`, `CreateAsync(LegacyFilterParameters)` (`Phrase`, `Context`, `Irreversible`, `WholeWord`, `ExpiresIn`), `UpdateAsync(id, LegacyFilterParameters)`, `DeleteAsync(id)`; `LegacyFilter` (`Id`, `Phrase`, `Context`, `ExpiresAt`, `Irreversible`, `WholeWord`). The doc comments say v1 filters are applied by the client (the server only stores them, except `Irreversible` ones), and that on a server with v2 the v1 endpoints show only the keyword filters.
- [ ] Tests: each path and body; the nested `keywords_attributes` with `_destroy`; an unknown filter action kept; the v1 paths and bodies, and both v1 fixtures.

### Task 20: Follow requests, blocks, mutes, domain blocks and reports

#### Files
- Create: `src/MastoSharp/Api/FollowRequestsApi.cs`, `Api/BlocksApi.cs`, `Api/MutesApi.cs`, `Api/DomainBlocksApi.cs`, `Api/ReportsApi.cs`, `Api/ReportParameters.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`FollowRequests`, `Blocks`, `Mutes`, `DomainBlocks`, `Reports`)
- Create: `tests/MastoSharp.Tests/Api/ModerationApisTests.cs`, fixtures `mastodon/follow-requests.json`, `blocks.json`, `mutes.json`, `domain-blocks.json`, `report.json`

#### Steps
- [ ] `FollowRequestsApi`: `GetAsync(Paging?)` returns a `Page<Account>`; `AuthorizeAsync(accountId)` and `RejectAsync(accountId)` return the `Relationship`.
- [ ] `BlocksApi.GetAsync(Paging?)` and `MutesApi.GetAsync(Paging?)` return a `Page<Account>` (by the opaque `Link` IDs); `DomainBlocksApi`: `GetAsync(Paging?)` returns a `Page<string>`, plus `BlockAsync(domain)` and `UnblockAsync(domain)`. Blocking and muting one account stay on `AccountsApi`. Nothing lists who blocked or muted the user, because no server exposes it; the README says so beside `Relationship.BlockedBy`.
- [ ] `ReportsApi.CreateAsync(ReportParameters)` (`AccountId`, `StatusIds`, `Comment`, `Forward`, `Category` (`ReportCategory`, Task 8), `RuleIds` from `InstanceApi.GetRulesAsync`) returns the `Report`.
- [ ] Tests: each path and body; paging through the `Link` header; a domain list.

### Task 21: Tags: followed and featured

#### Files
- Create: `src/MastoSharp/Api/TagsApi.cs`, `Api/FeaturedTagsApi.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Tags`, `FeaturedTags`)
- Create: `tests/MastoSharp.Tests/Api/TagsApiTests.cs`, fixtures `mastodon/tag.json`, `followed-tags.json`

#### Steps
- [ ] `TagsApi`: `GetAsync(name)` returns a `Tag` (with `Following` and `Featuring`); `FollowAsync(name)`, `UnfollowAsync(name)`; `GetFollowedAsync(Paging?)` returns a `Page<Tag>`; `FeatureAsync(name)` and `UnfeatureAsync(name)` (4.4).
- [ ] `FeaturedTagsApi`: `GetAsync`, `CreateAsync(name)`, `DeleteAsync(id)`; `GetSuggestionsAsync` returns an `IReadOnlyList<Tag>`.
- [ ] Tests: names with non-ASCII letters escaped in the path; each method's path; the followed tags' `Link` paging.

### Task 22: Search, trends, the directory and suggestions

#### Files
- Create: `src/MastoSharp/Api/SearchApi.cs`, `Api/SearchParameters.cs`, `Api/SearchType.cs`, `Api/TrendsApi.cs`, `Api/DirectoryApi.cs`, `Api/DirectoryParameters.cs`, `Api/SuggestionsApi.cs`
- Create: `src/MastoSharp/Models/SearchResults.cs`, `Models/TrendsLink.cs`, `Models/AccountSuggestion.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Search`, `Trends`, `Directory`, `Suggestions`)
- Create: `tests/MastoSharp.Tests/Api/DiscoveryApisTests.cs`, fixtures `mastodon/search.json`, `trends-tags.json`, `trends-statuses.json`, `trends-links.json`, `directory.json`, `suggestions.json`

#### Steps
- [ ] `SearchApi.SearchAsync(string query, SearchParameters)` returns `SearchResults` (`Accounts`, `Statuses`, `Hashtags`); parameters `Type` (`Accounts`, `Hashtags`, `Statuses`), `Resolve`, `Following`, `AccountId`, `ExcludeUnreviewed`, `MaxId`, `MinId`, `Limit`, `Offset` (search pages by offset, not by `Link`).
- [ ] `TrendsApi`: `GetTagsAsync(limit, offset)`, `GetStatusesAsync(limit, offset)` and `GetLinksAsync(limit, offset)` return an `IReadOnlyList` of `Tag`, `Status` or `TrendsLink`.
- [ ] `DirectoryApi.GetAsync(DirectoryParameters)` (`Order` `active` or `new`, `Local`, `Limit`, `Offset`) returns an `IReadOnlyList<Account>`.
- [ ] `SuggestionsApi`: `GetAsync(limit)` returns an `IReadOnlyList<AccountSuggestion>` (v2, with `Sources`); `RemoveAsync(accountId)`.
- [ ] Tests: each path and query; offset paging; the three result kinds; suggestion sources kept as open strings.

### Task 23: Notification policy and filtered notification requests

#### Files
- Modify: `src/MastoSharp/Api/NotificationsApi.cs`
- Create: `src/MastoSharp/Api/NotificationPolicyParameters.cs`, `Models/NotificationPolicy.cs`, `Models/NotificationRequest.cs`
- Create: `tests/MastoSharp.Tests/Api/NotificationPolicyTests.cs`, fixtures `mastodon/notification-policy.json`, `notification-requests.json`

#### Steps
- [ ] `NotificationsApi`: `GetPolicyAsync` and `UpdatePolicyAsync(NotificationPolicyParameters)` (`/api/v2/notifications/policy`, Mastodon 4.3: `for_not_following`, `for_not_followers`, `for_new_accounts`, `for_private_mentions`, `for_limited_accounts`, each `accept`, `filter` or `drop`); `GetRequestsAsync(Paging?)` returns a `Page<NotificationRequest>`; `GetRequestAsync(id)`, `AcceptRequestAsync(id)`, `DismissRequestAsync(id)`, `AcceptRequestsAsync(ids)`, `DismissRequestsAsync(ids)`; `GetRequestsMergedAsync` returns whether accepted requests have been merged into the notifications yet.
- [ ] Tests: paths and bodies; the policy values kept as open strings.

### Task 24: Collections

#### Files
- Create: `src/MastoSharp/Api/CollectionsApi.cs`, `Api/CollectionParameters.cs`
- Create: `src/MastoSharp/Models/Collection.cs`, `Models/CollectionItem.cs`, `Models/CollectionItemState.cs`, `Models/CollectionWithAccounts.cs`, `Models/ShallowTag.cs`
- Modify: `src/MastoSharp/Models/Status.cs` (`TaggedCollections`), `Models/Notification.cs` (`Collection`), `src/MastoSharp/MastodonClient.cs` (`Collections`)
- Create: `tests/MastoSharp.Tests/Api/CollectionsApiTests.cs`, fixtures `mastodon/collection.json`, `collection-with-accounts.json`, `collections.json`, `collection-item.json`, `status-tagged-collection.json`, `notification-added-to-collection.json`

#### Steps
- [ ] Read docs.joinmastodon.org's `/methods/collections/`, `/entities/Collection/`, `/entities/CollectionItem/`, `/entities/CollectionWithAccounts/` and the client guide `/client/collections/` first. Where the guide and the methods page differ (the guide writes `GET /api/v1/:account_id/collections`), the methods page wins. The JSON wrappers (`{"collection": …}`, `{"collections": […]}`, `{"collection_item": …}`) are unwrapped inside the client: the caller gets the entity, never a one-member wrapper type.
- [ ] `CollectionsApi` (`MastodonClient.Collections`, Mastodon 4.6, API version 10, `ServerFeature.Collections`):
  - `CreateAsync(CollectionParameters)` (`Name`, up to 40 characters, required; `Description`, up to 100; `Language`; `TagName`; `Sensitive`; `Discoverable`; `AccountIds`) returns the `Collection`;
  - `GetAsync(id)` returns a `CollectionWithAccounts` (`Collection` and `Accounts`), anonymously too;
  - `GetForAccountAsync(accountId, int? limit, int? offset)` (an account's discoverable collections, or all of the user's own) and `GetContainingAsync(accountId, int? limit, int? offset)` (`in_collections`) return an `IReadOnlyList<Collection>`;
  - `UpdateAsync(id, CollectionParameters)` (every field but `AccountIds`), `DeleteAsync(id)`;
  - `AddAccountAsync(collectionId, accountId)` returns the `CollectionItem`; `RemoveItemAsync(collectionId, itemId)`; `RevokeAsync(collectionId, itemId)` (a featured user withdrawing consent).
- [ ] `Collection`: `Id`, `AccountId`, `Uri`, `Url`, `Name`, `Description` (HTML, untrusted), `Language`, `Local`, `Sensitive`, `Discoverable`, `Tag` (a `ShallowTag`), `CreatedAt`, `UpdatedAt`, `ItemCount`, `Items`. `CollectionItem`: `Id`, `AccountId`, `State` (`CollectionItemState`, an open enum: `pending`, `accepted`, `rejected`, `revoked`), `CreatedAt`.
- [ ] `Status.TaggedCollections` (the collections whose address a post's text holds), `Notification.Collection` (on `added_to_collection` and `collection_update`), each null or empty where the server sends nothing. The instance's collection limits (`InstanceConfiguration.Collections`, 5.0) are Task 6's. `CollectionParameters` is checked against no limit of its own: the server's limits come from the instance, and its 422 names what was too long.
- [ ] Tests: each path, query and body; the unwrapping of each wrapper; an anonymous `GetAsync`; a 403 for deleting another's collection; every item state and an unknown one; the status, notification and instance fixtures; round-trips.

### Task 25: Announcements and annual reports

#### Files
- Create: `src/MastoSharp/Api/AnnouncementsApi.cs`, `Api/AnnualReportsApi.cs`
- Create: `src/MastoSharp/Models/Announcement.cs`, `Models/AnnouncementReaction.cs`, `Models/AnnouncementAccount.cs`, `Models/AnnouncementStatus.cs`, `Models/AnnualReport.cs`, `Models/AnnualReportState.cs`, `Models/AnnualReportsResults.cs`
- Create: `src/MastoSharp/Streaming/AnnouncementEvent.cs`, `Streaming/AnnouncementReactionEvent.cs`, `Streaming/AnnouncementDeleteEvent.cs`
- Modify: `src/MastoSharp/Streaming/StreamMessageParser.cs`, `src/MastoSharp/MastodonClient.cs` (`Announcements`, `AnnualReports`)
- Create: `tests/MastoSharp.Tests/Api/AnnouncementsApiTests.cs`, `Api/AnnualReportsApiTests.cs`, fixtures `mastodon/announcements.json`, `stream-announcement.json`, `stream-announcement-reaction.json`, `stream-announcement-delete.json`, `mastodon/annual-reports.json`, `annual-report-state.json`, `mastodon/error-400-reactions-disabled.json`

#### Steps
- [ ] `AnnouncementsApi` (`MastodonClient.Announcements`, Mastodon 3.1, `ServerFeature.Announcements`): `GetAllAsync(bool withDismissed = false)` returns an `IReadOnlyList<Announcement>`; `DismissAsync(id)`; `AddReactionAsync(id, string name)` and `RemoveReactionAsync(id, string name)` (a Unicode emoji or a custom emoji's shortcode, escaped in the path). On Mastodon 5.0 a server or an announcement can refuse reactions: `Announcement.ReactionsAllowed` (null on older servers, which always allow them) says so, and a reaction it refuses is a `MastodonBadRequestException`.
- [ ] `Announcement`: `Id`, `Content` (HTML, untrusted), `StartsAt`, `EndsAt`, `AllDay`, `PublishedAt`, `UpdatedAt`, `Read`, `Mentions`, `Statuses`, `Tags`, `Emojis`, `Reactions` (`AnnouncementReaction`: `Name`, `Count`, `Me`, `Url`, `StaticUrl`), `ReactionsAllowed`.
- [ ] Streaming: `announcement` (the `Announcement`), `announcement.reaction` (`Name`, `Count`, `AnnouncementId`) and `announcement.delete` (the ID) become `AnnouncementEvent`, `AnnouncementReactionEvent` and `AnnouncementDeleteEvent`, public `sealed record`s with public constructors like the others (Task 11), no longer `UnknownStreamEvent`.
- [ ] `AnnualReportsApi` (`MastodonClient.AnnualReports`, Mastodon 4.3, `ServerFeature.AnnualReports`; offered from 10 to 31 December, which `Instance.Wrapstodon`, the campaign year or null, tells): `GetAllAsync` returns `AnnualReportsResults` (`Reports`, and the `Accounts` and `Statuses` they refer to); `GetAsync(int year)` (4.4; a 404 when there is none); `GetStateAsync(int year)` returns an `AnnualReportState` (an open enum: `available`, `generating`, `eligible`, `ineligible`; 4.6, API version 8, `ServerFeature.AnnualReportGeneration`); `GenerateAsync(int year)` returns whether the report is ready (200) or being generated (202); `MarkReadAsync(int year)`.
- [ ] `AnnualReport`: `Year`, `AccountId`, `SchemaVersion`, `ShareUrl`, and `Data` as a `JsonElement`: its shape changes with `SchemaVersion` and is not documented field by field, so the library passes it on for the caller to read, and the doc comment says so. `JsonElement` serializes through the source-generated context with no reflection.
- [ ] Tests: each path and body; a reaction name with a custom shortcode and with a Unicode emoji, escaped; the 400 for disabled reactions; `ReactionsAllowed` null, true and false; the three stream events through `EnqueueMessage` and through public constructors; every report state and an unknown one; `Data` round-tripping unchanged; 200 and 202 from `GenerateAsync`.

### Task 26: Web Push subscriptions

#### Files
- Create: `src/MastoSharp/Api/PushApi.cs`, `Push/PushSubscriptionParameters.cs`, `Push/PushAlerts.cs`, `Push/PushPolicy.cs`
- Create: `src/MastoSharp/Models/WebPushSubscription.cs`
- Create: `src/MastoSharp/Push/WebPushKeys.cs`, `Push/WebPushDecryptor.cs`, `Push/PushNotification.cs`, `Push/WebPushDecryptionException.cs`
- Modify: `src/MastoSharp/MastodonClient.cs` (`Push`)
- Create: `tests/MastoSharp.Tests/Api/PushApiTests.cs`, `Push/WebPushDecryptorTests.cs`, fixtures `mastodon/push-subscription.json`

#### Steps
- [ ] `PushApi` (`MastodonClient.Push`, `ServerFeature.WebPush`): `SubscribeAsync(PushSubscriptionParameters)` (`Endpoint`, the `P256dh` and `Auth` keys, `Standard` (4.4: RFC 8291's `aes128gcm` encoding instead of the older draft's `aesgcm`), `Alerts` (a `PushAlerts` with one `bool?` per notification type, the open ones keyed by `NotificationType`), `Policy` (`PushPolicy`: `all`, `followed`, `follower`, `none`)) returns a `WebPushSubscription` (`Id`, `Endpoint`, `Standard`, `Alerts`, `ServerKey`); `GetAsync`; `UpdateAsync(PushAlerts, PushPolicy?)`; `UnsubscribeAsync`. One subscription per token, as Mastodon keeps it.
- [ ] The doc comments say who needs this: an application with an endpoint that receives pushes (a mobile app, or a relay a desktop app polls); a desktop application that stays connected streams instead (Task 11).
- [ ] `WebPushKeys.Create()` makes a P-256 key pair (`ECDiffieHellman`) and a 16-byte auth secret, and gives the public key and the secret as base64url for `SubscribeAsync`; `Export` and `Import` keep them between runs, and their `ToString()` shows neither the private key nor the secret.
- [ ] `WebPushDecryptor.Decrypt(WebPushKeys keys, ReadOnlySpan<byte> body, string? contentEncoding, string? encryptionHeader, string? cryptoKeyHeader)` returns a `PushNotification` (`NotificationId`, `NotificationType`, `Title`, `Body`, `Icon`, `PreferredLocale`, `AccessToken` (the token the subscription was made with, so the receiver knows which account it is for; never logged)): `aes128gcm` (RFC 8291 and RFC 8188, the header inside the body) and `aesgcm` (the draft, with the `Encryption` and `Crypto-Key` headers), on HKDF, `ECDiffieHellman` and `AesGcm` from the BCL; any failure is a `WebPushDecryptionException` that names no key.
- [ ] Tests: each path and body (alerts as `data[alerts][…]`, the policy, `standard`); RFC 8291's worked example decrypted to its plaintext; a hand-made `aesgcm` message, encrypted in the test with a second key pair, decrypted; a wrong key and a cut body each failing with the exception; the keys and the token absent from `ToString()` and the captured logs.

### Task 27: Admin: accounts and reports

#### Files
- Create: `src/MastoSharp/Admin/AdminAccountsApi.cs`, `Admin/AdminAccountParameters.cs`, `Admin/AdminAccountAction.cs`, `Admin/AdminAccountActionParameters.cs`, `Admin/AdminReportsApi.cs`, `Admin/AdminReportParameters.cs`, `Admin/AdminApi.cs`
- Create: `src/MastoSharp/Admin/AdminAccount.cs`, `Admin/AdminIp.cs`, `Admin/AdminReport.cs` (the `Role` entity is Task 5's, in `Models/`), and one file for each other object they hold
- Modify: `src/MastoSharp/Auth/OAuthScopes.cs` (every `admin:` scope), `src/MastoSharp/MastodonClient.cs` (`Admin`)
- Create: `tests/MastoSharp.Tests/Admin/AdminAccountsApiTests.cs`, `Admin/AdminReportsApiTests.cs`, fixtures `mastodon/admin-accounts.json`, `admin-account.json`, `admin-reports.json`, `admin-report.json`

#### Steps
- [ ] Read docs.joinmastodon.org's `/methods/admin/accounts/`, `/methods/admin/reports/` and their entities first; every method and attribute there is covered and ticked in `docs/coverage.md`.
- [ ] `MastodonClient.Admin` is an `AdminApi` holding the admin groups (`Admin.Accounts`, `Admin.Reports`, and Task 28's), so the everyday surface stays uncluttered. A user without the right gets a `MastodonForbiddenException`; the doc comments name the scope each method needs.
- [ ] `AdminAccountsApi`: `GetAsync(AdminAccountParameters, Paging?)` (v2: `Origin`, `Status`, `Permissions`, `RoleIds`, `InvitedBy`, `Username`, `DisplayName`, `ByDomain`, `Email`, `Ip`) returns a `Page<AdminAccount>`; `GetAsync(id)`; `ApproveAsync`, `RejectAsync`, `DeleteAsync`, `EnableAsync`, `UnsilenceAsync`, `UnsuspendAsync`, `UnsensitiveAsync`; `ActAsync(id, AdminAccountActionParameters)` (`Type`, an `AdminAccountAction` open enum: `none`, `sensitive`, `disable`, `silence`, `suspend`; `ReportId`, `WarningPresetId`, `Text`, `SendEmailNotification`).
- [ ] `AdminReportsApi`: `GetAsync(AdminReportParameters, Paging?)` (`Resolved`, `AccountId`, `TargetAccountId`) returns a `Page<AdminReport>`; `GetAsync(id)`; `UpdateAsync(id, ReportCategory?, IReadOnlyList<string>? ruleIds)`; `AssignToSelfAsync`, `UnassignAsync`, `ResolveAsync`, `ReopenAsync`, each returning the `AdminReport`.
- [ ] Tests: each path, query and body; the v2 account query with arrays; every account action; the report state changes; a 403 for a user without the right; an unknown action kept.

### Task 28: Admin: the server

#### Files
- Create: `src/MastoSharp/Admin/AdminDomainBlocksApi.cs`, `Admin/AdminDomainAllowsApi.cs`, `Admin/AdminEmailDomainBlocksApi.cs`, `Admin/AdminIpBlocksApi.cs`, `Admin/AdminCanonicalEmailBlocksApi.cs`, `Admin/AdminTrendsApi.cs`, `Admin/AdminTagsApi.cs`, `Admin/AdminMetricsApi.cs`, `Admin/AdminServerChecksApi.cs`, with their parameters and entities (`AdminDomainBlock`, `AdminDomainAllow`, `AdminEmailDomainBlock`, `AdminIpBlock`, `AdminCanonicalEmailBlock`, `AdminTag`, `AdminDimension`, `AdminMeasure`, `AdminCohort`, `AdminServerCheck` and their parts, each in its own file)
- Modify: `src/MastoSharp/Admin/AdminApi.cs`
- Create: `tests/MastoSharp.Tests/Admin/AdminServerApisTests.cs`, `Admin/AdminMetricsApiTests.cs`, a fixture per entity under `Fixtures/mastodon/`

#### Steps
- [ ] Read docs.joinmastodon.org's remaining `/methods/admin/` pages (domain blocks, domain allows, e-mail domain blocks, IP blocks, canonical e-mail blocks, trends, tags, dimensions, measures, retention) and the 5.0 server checks first; every method and attribute is covered and ticked.
- [ ] One group per page on `AdminApi`: list, get, create, update and delete where the page has them; `AdminCanonicalEmailBlocksApi.TestAsync(email)`; `AdminTrendsApi`'s approve and reject for links, statuses and tags; `AdminTagsApi`'s get and update; `AdminMetricsApi.GetDimensionsAsync`, `GetMeasuresAsync` and `GetRetentionAsync`, which take the keys and the date range and return the server's data as typed records (`AdminDimension`, `AdminMeasure`, `AdminCohort`); `AdminServerChecksApi.GetAsync` (`GET /api/v2/admin/server_checks`, 5.0, `ServerFeature.AdminServerChecks`).
- [ ] Open enums for every documented string value (a domain block's `Severity`, an IP block's `Severity`, the dimension and measure keys), keeping unknown ones.
- [ ] Tests: each path, query and body; the date range in the metrics' bodies, in ISO 8601 and the invariant culture; each fixture parsed and round-tripped.

### Task 29: Emoji reactions on posts

#### Files
- Create: `src/MastoSharp/Extensions/ReactionsApi.cs`, `Extensions/EmojiReaction.cs`, `Extensions/EmojiReactionAccounts.cs`
- Create: `src/MastoSharp/Models/PleromaStatusExtensions.cs` (internal: the `pleroma` object on a status, as the wire has it)
- Modify: `src/MastoSharp/Models/Status.cs` (`EmojiReactions`, the internal `Pleroma` property), `src/MastoSharp/MastodonClient.cs` (`Reactions`)
- Create: `tests/MastoSharp.Tests/Extensions/ReactionsApiTests.cs`, fixtures `akkoma/status-reactions.json`, `pleroma/status-reactions-custom.json`, `pleroma/reactions-by.json`, `mastodon/status-reactions-fedibird.json`, and one for each other server whose documentation shows the shape

#### Steps
- [ ] Read each server's documentation of reactions first: Akkoma's and Pleroma's `/api/v1/pleroma/statuses/:id/reactions` (`PUT` and `DELETE …/:emoji`, `GET` with or without the emoji), Fedibird's emoji-reaction endpoints, and those of Iceshrimp.NET's and Sharkey's Mastodon layers. The exact paths and shapes go in `docs/coverage.md`'s extensions part with their sources.
- [ ] `Status.EmojiReactions`: an `IReadOnlyList<EmojiReaction>` (`Name`, a Unicode emoji or a custom emoji's shortcode; `Count`; `Me`; `Url` and `StaticUrl` for a custom one; `AccountIds` where the server sends them), taken from whichever field the server uses (`pleroma.emoji_reactions` on Akkoma and Pleroma, `emoji_reactions` on Fedibird and the others), so a caller reads one list on every server; empty on Mastodon.
- [ ] How a field inside another object is read: a converter on a property sees only that property's value, never a sibling object, so `Status` gets an `internal` property `Pleroma` (`[JsonInclude]`, `[JsonPropertyName("pleroma")]`) of the internal type `PleromaStatusExtensions`, which mirrors the wire object; the public `EmojiReactions` is computed from it and from the top-level `emoji_reactions`, and marked `[JsonIgnore]`. The source generator supports `[JsonInclude]` on internal members; if the .NET 10 generator refuses it, the property is public with `[EditorBrowsable(EditorBrowsableState.Never)]` instead, and the task records which. The wire object is written back as it was read, so the round-trip rule (Task 4) still holds. Task 30 reads the rest of the `pleroma` object the same way.
- [ ] `ReactionsApi` (`MastodonClient.Reactions`, `ServerFeature.EmojiReactions`): `ReactAsync(statusId, string emoji)` and `UnreactAsync(statusId, string emoji)`, each returning the `Status`; `GetAsync(statusId, string? emoji)` returns an `IReadOnlyList<EmojiReactionAccounts>` (the reaction and the accounts that made it). The path is chosen from the `ServerInfo` the client was given (`MastodonClientOptions.Server`, added here, null meaning "detect once on first use and keep it"); on a server with no known reaction API the call throws `NotSupportedException` naming the software, before any request.
- [ ] Tests: each server's paths, with a Unicode emoji, a custom shortcode and a skin-tone sequence escaped; each fixture read into the same list; Mastodon's status with an empty list; the `NotSupportedException` on Mastodon and on an unknown server; detection done once for many calls.

### Task 30: The other servers' extensions: chats, the bubble timeline, local-only and expiring posts, their quotes, interaction policies

#### Files
- Create: `src/MastoSharp/Extensions/ChatsApi.cs`, `Extensions/Chat.cs`, `Extensions/ChatMessage.cs`, `Extensions/ChatMessageParameters.cs`
- Create: `src/MastoSharp/Extensions/InteractionPoliciesApi.cs`, `Extensions/InteractionPolicy.cs`, `Extensions/InteractionPolicyRule.cs`, `Extensions/InteractionPolicyValue.cs`, `Extensions/DefaultInteractionPolicies.cs`, `Extensions/InteractionRequestsApi.cs`, `Extensions/InteractionRequest.cs`
- Create: `src/MastoSharp/Extensions/ChatUpdateEvent.cs` (a stream event, in `Extensions/` with the chats), `Models/PleromaAccountExtensions.cs` (internal)
- Modify: `src/MastoSharp/Api/TimelinesApi.cs` (`GetBubbleAsync`), `Api/PostStatusParameters.cs`, `Api/StatusesApi.cs` (`quote_id`), `Models/Status.cs`, `Models/Account.cs`, `Models/PleromaStatusExtensions.cs`, `Models/NotificationType.cs` (`PleromaChatMention`), `Models/StatusVisibility.cs` (`Local`), `Json/QuoteConverter.cs`, `Streaming/StreamMessageParser.cs`, `src/MastoSharp/MastodonClient.cs` (`Chats`, `InteractionPolicies`, `InteractionRequests`)
- Create: `tests/MastoSharp.Tests/Extensions/ChatsApiTests.cs`, `Extensions/InteractionPoliciesTests.cs`, `Extensions/PostingExtensionsTests.cs`, fixtures under `pleroma/`, `akkoma/`, `gotosocial/` and `mastodon/` (glitch-soc) for each shape below

#### Steps
- [ ] Read each server's documentation of the extension first, and record the source of each in `docs/coverage.md`.
- [ ] Pleroma's chats (`ServerFeature.Chats`; Akkoma removed them): `ChatsApi`: `GetAllAsync(Paging?)`, `GetOrCreateAsync(accountId)`, `GetAsync(chatId)`, `GetMessagesAsync(chatId, Paging?)`, `SendAsync(chatId, ChatMessageParameters)` (`Content`, `MediaId`, `IdempotencyKey`), `DeleteMessageAsync(chatId, messageId)`, `MarkReadAsync(chatId, string? lastReadId)`; the `pleroma:chat_mention` notification type and the `pleroma:chat_update` stream event, typed like the others.
- [ ] Akkoma's bubble timeline (`ServerFeature.BubbleTimeline`): `TimelinesApi.GetBubbleAsync(Paging?)`.
- [ ] Local-only posts (`ServerFeature.LocalOnlyPosts`): glitch-soc's and Hometown's `local_only` on posting (`PostStatusParameters.LocalOnly`) and on `Status.LocalOnly`; Akkoma's and Pleroma's `local` visibility (`StatusVisibility.Local`).
- [ ] Expiring posts (`ServerFeature.ExpiringPosts`, Akkoma and Pleroma): `PostStatusParameters.ExpiresIn` and `Status.ExpiresAt` from the `pleroma` object.
- [ ] Quotes on Akkoma and Pleroma: posting sends `quote_id` there instead of `quoted_status_id`, chosen from the client's server (`MastodonClient.GetServerAsync`, Task 6); `QuoteConverter` also reads their top-level `quote` shape, and `Status.Quote` falls back to `pleroma.quote` through the internal `Pleroma` property (Task 29's mechanism), into the same `Quote`, so a caller reads quotes the same way on every server.
- [ ] GoToSocial's interaction policies (`ServerFeature.InteractionPolicies`): `Status.InteractionPolicy` (`CanFavorite`, `CanReply`, `CanReblog`, each an `InteractionPolicyRule` with `Always` and `WithApproval` lists of `InteractionPolicyValue`, an open enum: `public`, `followers`, `following`, `mutuals`, `mentioned`, `author`, `me`, or an account URI); `PostStatusParameters.InteractionPolicy`; `InteractionPoliciesApi.GetDefaultsAsync` and `UpdateDefaultsAsync(DefaultInteractionPolicies)`; `InteractionRequestsApi`: `GetAsync(Paging?)`, `GetAsync(id)`, `AcceptAsync(id)`, `RejectAsync(id)`. The wire's British spelling of "favorite" stays in `WireNames`.
- [ ] Every other field the four servers add to `Status` and `Account` under their own objects (`pleroma`, `akkoma`) and that a client can use (the plain-text content, the conversation ID, the parent's handle) becomes a nullable property, read from wherever the server puts it; the rest stays ignored, as unknown members are.
- [ ] Tests: each path and body; each fixture read; `quote_id` sent to Akkoma and `quoted_status_id` to Mastodon; a local-only post on glitch-soc and on Akkoma; every interaction-policy value and an account URI; the chat notification and stream event.

### Task 31: The feature table for the other servers

#### Files
- Modify: `src/MastoSharp/Servers/ServerFeatures.cs`
- Modify: `tests/MastoSharp.Tests/Servers/ServerFeaturesTests.cs`

#### Steps
- [ ] For each `ServerFeature`, read the documentation and changelog of GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET, Sharkey, Pixelfed and Fedibird (*Context*, *References*), and fill in the minimum version where a source says the feature exists, or `Unsupported` where a source says it does not (grouped notifications, the profile API, collections and quotes as Mastodon defines them are the likely ones; Friendica's list of the endpoints it answers with empty data counts as `Unsupported`). A comment at each entry names its source (a documentation page or a release's changelog). Where no source says, the entry stays `Unknown`. Fedibird and the Mastodon forks that report Mastodon's API version are answered from it, like Mastodon, plus their own extensions.
- [ ] `PostFormats` stays answered from the instance document on every server (Task 6), not from this table: a server's post formats can be turned off by its administrator.
- [ ] Tests: for each server, one supported, one unsupported and one unknown feature, at their version boundaries, with a git-describe version at the boundary for Akkoma.

### Task 32: ⏸ Checkpoint: the live suite against GoToSocial and Mastodon in Docker

#### Files
- Create: `docker-compose.test.yml`, `docker/caddy/Caddyfile`
- Create: `scripts/Start-LiveServers.ps1`, `scripts/Run-LiveTests.ps1`, `scripts/Stop-LiveServers.ps1`
- Create: `tests/MastoSharp.Tests/Live/LiveServer.cs`, `Live/LiveSignIn.cs`, `Live/LiveReadTests.cs`, `Live/LiveWriteTests.cs`, `Live/LiveStreamingTests.cs`, `Live/LiveAdminTests.cs`, `Streaming/ConfigureWebSocketTests.cs`
- Create: `TESTING.md`
- Modify: `.github/workflows/dotnet.yml` (the `live` job), `.github/dependabot.yml` (the compose images), `.gitignore` (`.env.live`)
- Modify: `src/MastoSharp/Streaming/StreamingOptions.cs` (`ConfigureWebSocket`)

#### Steps
- [ ] The scripts are PowerShell only: `pwsh` runs them on Windows (from the maintainer's Git Bash too) and on GitHub's Ubuntu runners, which have it, so one copy serves both. Every `docker compose` call in them and in the workflow passes `-f docker-compose.test.yml --env-file .env.live`, since compose reads only `.env` on its own.
- [ ] `docker-compose.test.yml`, after `sharp-sync`'s (a health check per service, named volumes), with pinned image versions, which Dependabot keeps current (`.github/dependabot.yml` gains the ecosystem its documentation names for compose files, `docker-compose` as of this writing, checked then):
  - `gotosocial`: the official image, SQLite, `GTS_HOST=localhost:8080`, `GTS_PROTOCOL=http` (which GoToSocial allows for testing), on port 8080; health: `GET /api/v1/instance`.
  - Mastodon 5.0's official images: `mastodon-web` (`bundle exec puma`, port 3000), `mastodon-streaming` (port 4000) and `mastodon-sidekiq`, over `postgres` and `redis`, with `RAILS_ENV=production`, `LOCAL_DOMAIN=localhost`, `ALTERNATE_DOMAINS` empty, `SINGLE_USER_MODE=false`, `RAILS_LOG_TO_STDOUT=true` and e-mail delivery off (`SMTP_DELIVERY_METHOD=test`, so confirmations never leave the container).
  - `caddy` in front of Mastodon, because Mastodon in production mode accepts only HTTPS and builds its links from `LOCAL_DOMAIN`: `tls internal` for `localhost` on port 443, `/api/v1/streaming*` to `mastodon-streaming:4000` and everything else to `mastodon-web:3000`, with `X-Forwarded-Proto` set. With `LOCAL_DOMAIN=localhost` and no port, the addresses Mastodon gives out (its streaming URL in the instance document, its OAuth pages) work from the host as they are. Port 443 must be free on the host; the start script checks it and says so if not.
- [ ] `Start-LiveServers.ps1`:
  1. stops any earlier run and removes its volumes;
  2. writes `.env.live` (ignored by git) with secrets generated for this run by the Mastodon image itself: `SECRET_KEY_BASE` (`bundle exec rails secret`), the three `ACTIVE_RECORD_ENCRYPTION_*` keys (`bin/rails db:encryption:init`), the VAPID pair (`bundle exec rails mastodon:webpush:generate_vapid_key`), and random database and Redis passwords;
  3. starts the services and waits for each health check, with a time limit per service that names the service that did not come up;
  4. prepares Mastodon: `bin/rails db:setup`, then `bin/tootctl accounts create alice --email alice@example.org --confirmed --role Owner` and `bob` the same without a role, taking each printed password;
  5. prepares GoToSocial: its `admin account create`, `confirm` and `promote` commands for `alice` (an admin), and `bob`;
  6. copies Caddy's root certificate out of its container;
  7. appends to `.env.live`, and prints, the variables the suite reads: `MASTOSHARP_LIVE_GOTOSOCIAL` and `MASTOSHARP_LIVE_MASTODON` (the two addresses), `MASTOSHARP_LIVE_CA` (the root certificate's path), and each account's e-mail and password (`MASTOSHARP_LIVE_ALICE_EMAIL` and so on, the same on both servers).
- [ ] `Run-LiveTests.ps1` loads `.env.live` and runs `dotnet test --filter Category=Live` once per server, with `MASTOSHARP_LIVE_SERVER` set to that server's address and `MASTOSHARP_LIVE_WRITE=1` and `MASTOSHARP_LIVE_ADMIN=1`, since both servers are throwaway; `Stop-LiveServers.ps1` stops them and removes the volumes.
- [ ] `LiveSignIn` gets tokens through the library's own sign-in, which the suite so tests end to end: it registers an app with the out-of-band redirect and the scopes `read write follow push`, plus `admin:read admin:write` for `alice`; opens the authorization URL with a cookie-keeping `HttpClient` that trusts `MASTOSHARP_LIVE_CA`; posts the server's sign-in form (reading its CSRF field where it has one) with the account's e-mail and password; approves the authorization form; takes the code from the out-of-band page; and calls `ExchangeCodeAsync`. Its errors say which form step failed, so a server whose forms change breaks this helper, not the library. If Mastodon's forms cannot be driven this way (a captcha, a step the helper cannot read), the start script makes Mastodon's tokens with `bin/rails runner` (a Doorkeeper application and an access token with those scopes) and writes them as `MASTOSHARP_LIVE_ALICE_TOKEN` and `MASTOSHARP_LIVE_BOB_TOKEN`; the task records why.
- [ ] `StreamingOptions.ConfigureWebSocket` (`Action<ClientWebSocketOptions>?`): a public hook for a caller's proxy, client certificate or certificate check, called on every connect and reconnect, which the suite uses to trust Caddy's root; `MastodonClientOptions.HttpClient` already covers REST. The suite trusts that one root only, never every certificate. `ConfigureWebSocketTests` shows, against `LoopbackWebSocketServer`, that the hook is called once per connect, a reconnect included, and that a header it sets reaches the server.
- [ ] `LiveServer` reads `MASTOSHARP_LIVE_SERVER` (one of the two addresses, or a real server), and either `MASTOSHARP_LIVE_TOKEN` or the account variables; every live test is a `[SkippableFact]` with the trait `Category=Live` and skips without them. Tests that post, follow or change anything also need `MASTOSHARP_LIVE_WRITE=1`, and admin tests `MASTOSHARP_LIVE_ADMIN=1`; nobody sets either against a real account with followers.
- [ ] Read tests: detection (and the API base URI it reports), the instance, verify credentials, each timeline's first page and its next page, a thread, notifications (grouped where supported), markers, lists, filters, search, trends, collections, announcements.
- [ ] Write tests, as `alice` with `bob` as the other party: post, edit, delete; a reply with a content warning; a Markdown post where the server lists Markdown; a poll; a media upload with a description; favorite, bookmark and boost, and undoing each; a quote of `bob`'s post where supported; a list created, given a member and deleted; a filter created and deleted; a collection created with `bob` and deleted (Mastodon); follow and unfollow `bob`. Each deletes what it made, in a `finally`.
- [ ] Admin tests: list accounts and find `bob`; a domain block created and deleted; dimensions over the last week; server checks on Mastodon.
- [ ] Streaming: subscribe to the user stream with `MultiplexMode.Auto`, have `bob` mention `alice`, and see the `NotificationEvent` within 30 s; on GoToSocial this checks its subscribe messages.
- [ ] `.github/workflows/dotnet.yml`: a separate `live` job on `ubuntu-latest` (the matrix jobs stay quick and run the unit tests, where the live suite skips), with `timeout-minutes: 30`: it runs `Start-LiveServers.ps1`, loads `.env.live` into the job's environment (each line appended to `$GITHUB_ENV`), runs `Run-LiveTests.ps1`, prints every service's logs when a step fails, and runs `Stop-LiveServers.ps1` in an `always()` step. It borrows `sharp-sync`'s steps (stale volumes removed first, health waits, logs on failure), not its layout, which runs the services inside the Ubuntu leg of its matrix.
- [ ] **Fallback:** Mastodon is the heavier of the two. If it cannot be made to come up and pass headless within this task, the `live` job runs GoToSocial only and still has to be green; plan-exec adds a "⚠️" task saying what failed and what was tried, amends *Done when* to say so, and the checkpoint below runs the Mastodon side by hand: through the script locally where it does come up there, else read-only against a real test account. GoToSocial failing is not covered by the fallback: it is small enough that it must work.
- [ ] `TESTING.md`, after `sharp-sync`'s: the Docker servers (Docker Desktop on Windows, which needs WSL 2 underneath for its engine, though every command is typed on Windows and no WSL shell is opened), the three scripts, the variables, running the read tests against a real test account, and that `MASTOSHARP_LIVE_WRITE` is never pointed at an account with real followers.
- [ ] plan-exec stops here once the `live` job is green (or green on GoToSocial under the fallback). The maintainer, in order:
  1. starts the servers: `pwsh scripts/Start-LiveServers.ps1`
  2. runs the suite against both: `pwsh scripts/Run-LiveTests.ps1`
  3. signs in through the sample against the local GoToSocial with JAWS, in the browser, as `alice` with the password the script printed: `dotnet run --project samples/MastoSharp.Samples.Cli -- signin http://localhost:8080`
  4. where a real test account is at hand, runs the read tests against it: `MASTOSHARP_LIVE_SERVER=<address> MASTOSHARP_LIVE_TOKEN=<token> dotnet test --filter Category=Live`
  5. stops the servers: `pwsh scripts/Stop-LiveServers.ps1`
  6. reports what failed.
- [ ] Each command goes on the clipboard and is shown on one line in inline backticks, one at a time (Git Bash syntax, as the maintainer's `!` prompt runs it).
- [ ] Each finding becomes a "➕" task before Task 33: a field no fixture has (a fixture and a fix), an endpoint that refuses a JSON body (a form body, with a comment naming the server), a sign-in step that failed, or GoToSocial refusing subscribe messages (Task 31's table then answers `StreamingMultiplex` as `Unsupported` for it, and `MultiplexMode.Auto` opens one socket per stream there).

### Task 33: Documentation and the API review

#### Files
- Modify: `README.md`, `CHANGELOG.md`, `CLAUDE.md`, `docs/coverage.md`, `tests/MastoSharp.Tests/ReadmeExampleTests.cs` (a test for each example the README gains)
- Modify: `src/MastoSharp/PublicAPI.Unshipped.txt` (review)
- Modify: `docs/plans/001-mastosharp-library.md` (this plan: ticks and as-built notes)

#### Steps
- [ ] Review `PublicAPI.Unshipped.txt` as a whole, as the 1.0.0 surface that will be hard to change: consistent names (`Get…Async`, `…Parameters`), the `CancellationToken` last with a default in every method, no public setter, no `List<T>`, no snake_case identifier, every gated member's doc comment naming its `ServerFeature`. Rename what reads badly now: nothing has shipped.
- [ ] `docs/coverage.md`: every line ticked, or marked with the reason it is not covered (an endpoint the documentation lists but deprecated with no server left using it). Nothing is left unticked without a reason.
- [ ] `README.md`: the coverage, by API group, linking `docs/coverage.md`; server support (the servers detected, from a handle, split domains, `ServerFeatures`, and that `Unknown` means "try it and handle the error"); grouped versus plain notifications; post formats; the extensions; the names and spelling note; streaming and gap filling; Web Push; the admin API; errors, timeouts (the advice on a caller's `HttpClient`) and rate limits; another server's timeline through an anonymous client; `RequireMediaDescriptions`; what is not covered (*Technical details*); *Contributing* (fixtures by hand, one type per file, the live suite in Docker).
- [ ] `CLAUDE.md`: as built, including the folder list, the open-enum and tolerance rules, the fixture rules, the live servers and the release steps.
- [ ] `CHANGELOG.md`: `[Unreleased]` complete, describing 1.0.0 by area rather than task by task.
- [ ] This plan: tick what is done, and note any change made while building it.
- [ ] Validation commands pass, and the `live` job is green.

### Task 34: ⏸ Checkpoint: release 1.0.0

#### Files
- Modify: `src/MastoSharp/PublicAPI.Shipped.txt`, `src/MastoSharp/PublicAPI.Unshipped.txt`, `CHANGELOG.md` (`[1.0.0]`), `README.md` (*Status*)

#### Steps
- [ ] Move every line of `PublicAPI.Unshipped.txt` into `PublicAPI.Shipped.txt`; move `[Unreleased]` to `## [1.0.0] - <date>`; `README.md`'s *Status* says 1.0.0 is released and breaking changes come only in a major version. Merge to `master`; CI is green.
- [ ] plan-exec creates the GitHub side itself: the `nuget` environment restricted to `v*` tags (`gh api -X PUT repos/Oire/masto-sharp/environments/nuget` with a tag deployment policy) and the `NUGET_USER` secret (`gh secret set NUGET_USER --repo Oire/masto-sharp`), asking the maintainer for the nuget.org user name, which is not secret but is the maintainer's.
- [ ] plan-exec stops here. The maintainer, in order:
  1. on nuget.org, creates the Trusted Publishing policy for `Oire/masto-sharp`, `release.yml` and the `nuget` environment, as the block at the top of `release.yml` says;
  2. fetches the merged `master`: `git fetch origin`
  3. tags it, naming the commit so the tag cannot land on a task branch; this is the point of no return, since nuget.org versions are immutable: `git tag -a v1.0.0 origin/master -m "Version 1.0.0"`
  4. pushes the tag: `git push origin v1.0.0`
  5. checks that `Oire.MastoSharp` 1.0.0 is on nuget.org and the GitHub release has the changelog's notes.
- [ ] Each command goes on the clipboard and is shown on one line in inline backticks, one at a time.
- [ ] After the release, in a first pull request: turn on `EnablePackageValidation` with `PackageValidationBaselineVersion` 1.0.0, as the csproj's comment from `winforms-native-controls` says.

## Technical details

### API groups on `MastodonClient`

`Accounts`, `Statuses`, `Timelines`, `Notifications`, `GroupedNotifications`, `Conversations`, `Markers`, `Media`, `Polls`, `ScheduledStatuses`, `Lists`, `Filters`, `LegacyFilters`, `FollowRequests`, `Blocks`, `Mutes`, `DomainBlocks`, `Reports`, `Tags`, `FeaturedTags`, `Search`, `Trends`, `Directory`, `Suggestions`, `Collections`, `Announcements`, `AnnualReports`, `Push`, `Instance`, `Profile`, `Streaming`; `Admin`, which holds the admin groups (Tasks 27 and 28); and the extensions `Reactions`, `Chats`, `InteractionPolicies` and `InteractionRequests` (Tasks 29 and 30). The client's own address is `BaseUri`; `Instance` is the instance API group. Sign-in is `MastodonAuthorization` and server detection `ServerDetector`, both outside the client because they come before a token. None of the three is disposable: without a caller's `HttpClient` they share `DefaultHttpClient`.

### Names and spelling

C# names are American English (`FavoriteAsync`, `Favorited`, `GetFavoritesAsync`) and PascalCase, and otherwise follow Mastodon's own terms (`Status`, `Reblog`), so they are easy to find next to the documentation. Mastodon's paths, JSON names and notification type spell "favorite" the British way, as its developers wrote them; a server understands only that spelling, so the library sends it unchanged. Those wire strings live in `Http/WireNames.cs` (and in `[JsonPropertyName]` attributes that refer to it), the one place they appear. Doc comments say "boost" beside `Reblog` once. Mastodon 5.0's interface calls favorites "likes", bookmarks "saved posts" and lists "custom feeds", but its API keeps the old names, and so does the library; the doc comments mention the new names once each, so a caller searching for them finds the members.

Types that would clash with common BCL or framework names are named apart: `MastodonList` (not `List`), `StatusContext` (not `Context`), `StatusApplication` (not `Application`), `OAuthToken` (not `Token`), `AccountSource`, `AccountField`, `AccountRole`, `InstanceRule`, `StatusTranslation`, `AccountSuggestion`, `UserPreferences`, `LegacyInstance` (instance v1), `LegacyFilter` (filters v1). The sample's namespace is `Samples.Cli`, not `Samples.Console`: inside a namespace ending in `Console`, the name `Console` means that namespace, so `Console.WriteLine` no longer compiles and every call would have to be written `System.Console.WriteLine`, as `sharp-sync`'s sample does.

### Models

- Public models are `sealed record` types with `init` accessors, except `Account`, a plain `record` so that `CredentialAccount` can derive from it (each endpoint names its own type, so no polymorphic reading is needed); collections are `IReadOnlyList<T>` and never null: a missing or `null` collection reads as empty.
- IDs are strings. Order them with `MastodonId.Compare`, never by parsing to a number.
- Times are `DateTimeOffset`; a date-only value reads as midnight UTC; OAuth's times are Unix seconds (`UnixTimeConverter`).
- HTML (`Content`, `Note`, a field's `Value`) is passed on as the server sent it: untrusted, for the caller to sanitize.
- Open enums are `readonly record struct` types over a string, with known static values in PascalCase (`NotificationType.AdminSignUp` for `admin.sign_up`): `StatusVisibility`, `NotificationType`, `MediaType`, `QuoteState`, `QuoteApprovalPolicy`, `FilterContext`, `FilterAction`, `ListRepliesPolicy`, `ReportCategory`, `ServerSoftware`, `StatusContentType`, `OAuthPrompt`, `AccountStateErrorCode`, `CollectionItemState`, `AnnualReportState`, `PushPolicy`, `AdminAccountAction`, `InteractionPolicyValue` and the admin ones. An unknown value is kept, is unequal to every known one, and round-trips. Closed C# enums are only for values the library itself defines (`ServerFeature`, `FeatureSupport`, `MultiplexMode`, `ExpandAccounts`, `SearchType`).
- Wrapper objects the API sends around a single entity or list (`{"collection": …}`) are unwrapped inside the client; the caller never sees a wrapper type.
- `MastodonJsonContext` is public, so a caller can serialize and deserialize the models (for a cache) without reflection. A round-trip test serializes, parses and serializes again, and compares the two JSON texts.

### Errors

- `MastodonException`: the base, with `IsTransient`.
- `MastodonApiException`: an HTTP error, with `StatusCode`, `Error`, `ErrorDescription` and `RateLimit`. Its subclasses:
  - `MastodonBadRequestException` (400: an empty search on Mastodon 5.0, a reaction to an announcement that refuses them, a malformed parameter);
  - `MastodonUnauthorizedException` (401): the token is missing, expired or revoked; signing in again is the cure;
  - `MastodonForbiddenException` (403);
  - `MastodonNotFoundException` (404, also what servers answer for a post the user may not see);
  - `MastodonConflictException` (409, markers);
  - `MastodonValidationException` (422), with `Details`: each field name with its list of `ValidationErrorDetail`s; Mastodon 5.0 also answers a failed authentication with 422 where it used to answer 200;
  - `MastodonRateLimitException` (429), with `RetryAfter`;
  - `MastodonServerException` (5xx).
- `MastodonConnectionException`: no response (DNS, refused, TLS, reset, the request timeout, a caller `HttpClient`'s own timeout).
- `MastodonResponseException`: a response that does not parse.
- `MediaProcessingTimeoutException`, `OAuthAuthorizationException`, `MastodonApiNotSupportedException` (detection found a server without Mastodon's API, Task 6), `StreamingConnectException` and `WebPushDecryptionException`.
- The library never retries a request and never waits out a rate limit: the caller's retry policy decides, from `IsTransient` and `RetryAfter`.

### Server detection

`DetectAsync(address)`, in order:

1. Read the address: a handle (`@alice@example.com` or `alice@example.com`) gives a user and a domain; a URL or a bare domain gives a host.
2. Fetch `/.well-known/nodeinfo` on that host, following redirects; take the 2.1 link, else 2.0, and fetch the document it names. The host of that document's final URI is the candidate API host.
3. When the typed host has no nodeinfo: for a handle, ask WebFinger on its domain (`acct:alice@example.com`) and take the host of its `self` link; for a domain, read `/.well-known/host-meta` and take the host of its `lrdd` template. Fetch nodeinfo on that host as in step 2.
4. Fetch `/api/v2/instance` on the candidate host, else `/api/v1/instance`; when neither answers there but the typed host's does, the typed host is the API host. The host that answered is `ApiBaseUri`; the document's `domain` (v2) or `uri` (v1) is `AccountDomain`; `api_versions.mastodon` is `MastodonApiVersion`.
5. Name the software (Task 6's rule) and parse its version. When step 4 found no instance document but nodeinfo named the software, throw `MastodonApiNotSupportedException`.

`ServerSoftware`'s known names, as nodeinfo's `software.name` gives them (each checked against a real server's or the project's own nodeinfo when Task 6 writes its fixture, and corrected here if it differs): `mastodon` (glitch-soc and Hometown too), `fedibird`, `gotosocial`, `akkoma`, `pleroma`, `friendica`, `mitra`, `Iceshrimp.NET` (corrected at Task 6 from `iceshrimp`: Iceshrimp.NET's own NodeInfo controller names it so; names match in any letter case), `sharkey`, `firefish`, `pixelfed`, `hollo`, `snac`, `takahe`, and `misskey`, which has no Mastodon API and is named so the caller can say what it found. Any other name is kept as reported.

The version strings each server reports, all of which `ServerVersion.TryParse` reads (Task 6 adds the formats of the other servers, from their fixtures):

- Mastodon: `5.0.0`, `4.6.3`; prereleases `5.0.0-rc.3`, `4.6.0-beta.1` and `4.5.0-nightly.2026-05-01`; glitch-soc `5.0.0+glitch`; Hometown `4.4.10+hometown-1.1.2`.
- GoToSocial: `0.20.1`, `0.20.1+git-abc1234`, and `0.20.1 git-abc1234` (with a space, which is not SemVer).
- Akkoma: `3.15.2`; git-describe builds `3.15.2-0-gabc1234` and `3.15.2-12-gabc1234-develop` (12 commits after 3.15.2, not a prerelease).
- Pleroma: `2.7.0`; the git-describe build `2.7.0-123-gabc1234-develop`.
- Instance v1 on Akkoma and Pleroma: `2.7.2 (compatible; Akkoma 3.15.2)`; the part after `compatible;` names the software and its version.

Feature gates compare only the major, minor and patch numbers (`ServerVersion.IsAtLeast`), so a prerelease and a git-describe build both count as their release. `MastodonApiVersion` is the better gate for Mastodon features added since 4.3.

### Server features

Each `ServerFeature` with its Mastodon minimum, checked against each endpoint's *Version history* when its task is built:

- 2.6 to 3.1: `Conversations` 2.6.0; `ScheduledStatuses` 2.7.0; `Polls` 2.8.0; `Markers`, `Directory`, `FeaturedTags` 3.0.0; `Bookmarks` 3.1.0; `MediaV2` 3.1.3
- 3.2 to 3.5: `AccountNotes` 3.2.0; `MuteDuration`, `FollowNotify`, `StreamingMultiplex` 3.3.0; `AccountLookup`, `SuggestionsV2` 3.4.0; `Edit`, `FamiliarFollowers`, `RemoveFromFollowers`, `TrendingStatusesAndLinks` 3.5.0
- 4.0 to 4.2: `InstanceV2`, `FiltersV2`, `Translation`, `FollowedTags`, `FollowLanguages` 4.0.0; `ExclusiveLists` 4.2.0
- 4.3: `GroupedNotifications`, `NotificationPolicy`, `UnreadCount`, `MultipleAccountsAndStatuses`, `LinkTimeline`, `AuthorizationServerMetadata`
- 4.4: `QuotesRead`, `Endorsements`, `FeatureTagsByName`, `FilterBlur`, `DeleteMedia`, `OAuthUserInfo` (Task 5)
- 4.5: `QuotesWrite` (posting quotes, the quote policy, listing and revoking quotes), `ContextAsyncRefresh`
- 4.6 (API versions 8 to 11): `ProfileApi`, `NotificationSupportedTypes`, `ExcludeDirect` (version 10); `AnnualReportGeneration` (version 8); `Collections` (version 10); `ImageDescriptions` (version 11, the avatar's and header's descriptions)
- 5.0 (API version 12): `HomeTimelineFilters`, `OAuthSignUp` (a caller holding the server metadata can also read its `prompt_values_supported`), `AccountState`, `AnnouncementReactionsSwitch`, `AdminServerChecks`
- Older, added with their tasks: `WebPush` 2.4.0; `Announcements` 3.1.0; `AnnualReports` 4.3.0; `FiltersV1` (every Mastodon; `Unsupported` where a server has only v2); the admin groups `AdminAccounts`, `AdminReports`, `AdminDomainBlocks`, `AdminDomainAllows`, `AdminEmailDomainBlocks`, `AdminIpBlocks`, `AdminCanonicalEmailBlocks`, `AdminTrends`, `AdminTags`, `AdminMetrics` and `AdminRetention`, each from the version its documentation page names
- Not Mastodon's, answered for the servers that have them (Tasks 29 to 31): `EmojiReactions`, `Chats`, `BubbleTimeline`, `LocalOnlyPosts`, `ExpiringPosts`, `InteractionPolicies`; glitch-soc's and Fedibird's from their own documentation
- From the instance document on every server, not from a version: `PostFormats` (Markdown and HTML posting, Task 6)

### Request bodies

API calls send JSON bodies through request types registered in `MastodonJsonContext`; Mastodon accepts JSON on every endpoint the library uses. App registration and the token endpoints use form bodies, as OAuth expects. Media and profile images go as multipart. An endpoint the live suite finds refusing JSON on some server switches to a form body, with a comment naming the server.

### Streaming

One `StreamingConnection` per account; in multiplexed mode one socket carries every subscription. A reconnect, in order:

1. the socket fails (an error, a close, or no pong within the keep-alive timeout);
2. the reader receives a `DisconnectedEvent` with the delay before the next attempt;
3. after the delay, the connection opens a socket and sends every subscription again;
4. the reader receives a `ConnectedEvent` with `IsReconnect` true, `DisconnectedAt` and `LastEventAt`;
5. the caller fetches what it missed for each view with `Pagination.FetchNewerAsync` and merges by ID with what the stream delivers from then on.

When the reader falls behind, the oldest buffered events are dropped, and the next thing the reader receives is one `EventsDroppedEvent` with the number dropped, which the caller treats like a reconnect.

### Not covered in this plan

The aim is the whole client API: every method and entity on docs.joinmastodon.org, and the extensions the other servers add, so `docs/coverage.md` decides, not this list. What stays out, and why:

- **Misskey's own API** (and that of Firefish's and Sharkey's Misskey side): a different API altogether, with its own notes, reactions, drive, channels, antennas and streaming. It belongs in a library of its own. Sharkey's and Iceshrimp.NET's Mastodon-compatible layers are covered like any other server's.
- **Server-to-server ActivityPub** (signing requests, fetching actors and objects directly): not a client API. Mastodon 5.0's servers that refuse unsigned actor fetches do not affect the client API.
- **Endpoints the documentation lists as removed** (the `/v1_alpha` collection routes, filters v1's removed parts, the old instance peers and activity endpoints where a server turned them off) are not added; a deprecated endpoint that some server still uses is (`POST /api/v1/accounts`).
- **The web interface's own routes** (settings pages, the web app's internal JSON): not an API.

## Post-completion

- **After 1.0.0:** breaking changes only in a major version; additions in minor versions, each with its changelog section and tag. Raise `PackageValidationBaselineVersion` with each later major version.
- **The live suite** runs in CI on every pull request; run it by hand against Akkoma or Pleroma when one is at hand, and add a Docker service for another server when its image can be prepared headless; add fixtures for what it finds.
- **Keep up with Mastodon:** read each release's developer notes for new endpoints, attributes and notification types, add them in a minor version, and move the Docker image's pin. Open enums absorb new values meanwhile; `ServerFeatures` gains an entry for each new gated feature.
- **Repository settings:** branch protection on `master` requiring the CI checks; the README's badges checked once the first CI run and the first package exist.
