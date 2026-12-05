# CLAUDE.md

Guidance for Claude Code (claude.ai/code) when working in this repository.

## What this is

MastoSharp (`Oire.MastoSharp`) is an open-source (Apache-2.0) Mastodon API client for .NET 10,
published on nuget.org. It covers the whole client API, not a subset, and works with Mastodon,
its forks (glitch-soc, Hometown, Fedibird) and the servers that implement Mastodon's client API
(GoToSocial, Akkoma, Pleroma, Friendica, Mitra, Iceshrimp.NET, Sharkey, Pixelfed and others),
including the extensions they add. It detects which server it is talking to and answers which
features that server supports. Misskey's own API is out of scope.

It has no UI and no user-facing text. It is built on `HttpClient` and `ClientWebSocket`, every
model is source-generated System.Text.Json, every call is async, a client is safe to share
between threads, and the package is trimming- and NativeAOT-compatible.

The plan it is built from is [docs/plans/completed/001-mastosharp-library.md](docs/plans/completed/001-mastosharp-library.md),
and [docs/coverage.md](docs/coverage.md) tracks every Mastodon method and entity.

## Commands

Run from the repository root. These are the validation commands, and every one is a CI step
(`.github/workflows/dotnet.yml`):

```bash
dotnet restore
dotnet format --verify-no-changes --no-restore
dotnet build --no-restore
dotnet test --no-build
dotnet build -c Release --no-restore
dotnet pack src/MastoSharp/MastoSharp.csproj --no-build -c Release -o artifacts-rehearsal
dotnet publish samples/MastoSharp.Samples.Cli -c Release -p:PublishAot=true
```

The last one is the trimming and NativeAOT smoke test, and must publish with no warning. On
Windows it needs the Visual Studio C++ build tools, with `vswhere.exe` reachable on `PATH`.

CI also publishes the sample with `-p:PublishTrimmed=true` and runs the AOT build with
`--self-test` (`samples/MastoSharp.Samples.Cli/bin/Release/net10.0/<rid>/publish/MastoSharp.Samples.Cli --self-test`),
which must exit 0: `SelfTest.cs` parses embedded JSON and a stream message through the library.
A change to `SelfTest.cs`, the sample, or a model the self-test parses is checked with both.

## Solution layout

The solution file is **`MastoSharp.slnx`** (XML format), not a `.sln`.

- `src/MastoSharp`: the library, the only shipped package (`Oire.MastoSharp`). Each folder is its
  namespace:
  - the root (`Oire.MastoSharp`): `MastodonClient`, `MastodonClientOptions`, `MastoSharpInfo`,
    `Paging`, `Page<T>`, `Pagination`, `GapFill<T>`, `MastodonId`, `RateLimitStatus`, the
    exceptions and `ValidationErrorDetail`;
  - `Api/`: one class per API group (`TimelinesApi`, `StatusesApi` and the rest), reached through
    `MastodonClient`'s properties, with their parameter records (`PostStatusParameters` and the
    rest) and the internal request bodies;
  - `Models/`: the entities and their open enums;
  - `Auth/`: sign-in (`MastodonAuthorization`, `LoopbackRedirectListener`, `OAuthScopes`);
  - `Servers/`: detection (`ServerDetector`, `ServerInfo`, `ServerSoftware`, `ServerVersion`) and
    features (`ServerFeature`, `ServerFeatures`, and one internal table per other server,
    `GoToSocialFeatures` and the rest, each entry naming its source);
  - `Streaming/`: the streaming connection, its transport and its events;
  - `Push/`: Web Push keys, decryption and the subscription's parameters;
  - `Admin/`: the moderation API's groups, parameters and entities (`MastodonClient.Admin`);
  - `Extensions/`: the API groups and entities the other servers add (reactions, chats,
    interaction policies);
  - `Json/`: `MastodonJsonContext` (public), `InternalJsonContext` and the converters;
  - `Http/`: the internal request pipeline (`MastodonHttp`, `QueryBuilder`, `WireNames`) and the
    shared default `HttpClient`.
- `tests/MastoSharp.Tests`: xUnit and AwesomeAssertions, in the same folders as the library, with
  `TestSupport/` (`FakeHttpHandler`, `Fixture`, `ServerRoutes`, `LoopbackWebSocketServer`,
  `CapturingLoggerProvider`), `Fixtures/<server>/`, `Live/` (the live suite),
  `SourceLayoutTests` and `ReadmeExampleTests`.
- `samples/MastoSharp.Samples.Cli`: a console sample, and the trimming and NativeAOT smoke test.
  Its namespace is `Samples.Cli`, not `Samples.Console`, which would hide `System.Console`.
- `docs/coverage.md`: the coverage checklist. `docs/plans/`: the implementation plans.
- `docker-compose.test.yml`, `docker/` and `scripts/`: the live suite's servers and scripts
  (`TESTING.md`), and `Get-ChangelogSection.ps1`, which the release workflow reads its notes with.

## Conventions

- `net10.0` only. No multi-targeting.
- Namespaces are `Oire.MastoSharp.*`, one per folder. The assembly and package ID are both
  `Oire.MastoSharp`.
- **One type per file, strictly.** Every class, record, struct, interface, enum, delegate and
  exception has its own file, named after it (a generic type's arity left out: `Page<T>` in
  `Page.cs`), in the library, the tests and the sample alike, and no type is nested in another,
  private helpers included. A JSON object inside an entity is its own type in its own file,
  named after its owner (`InstanceConfiguration`). `SourceLayoutTests` enforces it. The one
  exception is a `Program.cs` of top-level statements, which that test names. Global usings go
  in the csproj (`<Using Include="…" />`), never in a `GlobalUsings.cs`.
- **Names:** C# identifiers are PascalCase (types, members, constants, open-enum values) and
  camelCase (parameters and locals), never snake_case. Mastodon's wire format is snake_case, and
  only the wire is: `MastodonJsonContext`'s naming policy turns `SpoilerText` into
  `spoiler_text`, `QueryBuilder` writes query names from the same policy, and a
  `[JsonPropertyName]` appears only where the policy cannot produce the wire name.
- **American English** in names and prose (`FavoriteAsync`, `Favorited`). Mastodon's paths,
  JSON names and notification type spell "favorite" the British way, and a server understands
  only its own spelling, so those wire strings live in one place, `Http/WireNames.cs` (and in
  the `[JsonPropertyName]` attributes that refer to it).
- Public models are `sealed record` with `init` accessors (except `Account`, `PreviewCard` and
  `Status`, plain `record`s so that `CredentialAccount`, `TrendsLink`, `AdminTrendsLink` and
  `AdminTrendsStatus` can derive from them).
  Collections are `IReadOnlyList<T>`, never null: a missing or `null` collection reads as empty.
  No public setters, no `List<T>` on the public surface. The JSON source generator sets every
  `init` property, passing `null` for one the JSON lacks, which overwrites an initializer, so a
  non-nullable collection, string or object coalesces in its accessor:
  `{ get; init => field = value ?? []; } = [];` (or `?? string.Empty`, `?? new()`).
- **Open enums and tolerance.** Every string value a server may extend (notification types,
  visibility, media types, quote states, the admin ones and the rest) is an open enum: a
  `readonly record struct` over a `string? Value`, with known values as static PascalCase
  properties (`NotificationType.AdminSignUp` for `admin.sign_up`), `OpenEnumConverter<T>` and an
  explicit `IOpenEnum<T>.FromValue`. An unknown value is kept, equals no known one, and
  round-trips. Closed C# enums are only for values the library itself defines (`ServerFeature`,
  `FeatureSupport`, `MultiplexMode`, `ExpandAccounts`, `SearchType`, `DirectoryOrder`). A model
  never fails on what a server adds or leaves out: unknown members are skipped, a missing or
  `null` collection is empty, times are `DateTimeOffset` read by the context-wide
  `FlexibleDateConverter` (a date alone is midnight UTC; OAuth's times are Unix seconds), an ID a
  server sends as a number reads as a string (`StringOrNumberConverter`), and IDs are compared
  with `MastodonId.Compare`, never parsed as numbers. Every model round-trips through
  `MastodonJsonContext`.
- Every call is async and takes a `CancellationToken`, last, defaulting to `default` (an
  interface a caller implements, such as `IStreamingTransport`, takes it without a default).
- **Method names in an API group:** where a group has both a list and a single item, a paged
  list (`Page<T>`, taking `Paging`) is `GetAsync` and the single item `GetByIdAsync`
  (`Notifications`, `ScheduledStatuses`, `Chats`, the admin groups); an unpaged list is
  `GetAllAsync` and the single item `GetAsync` (`Lists`, `Filters`, `AnnualReports`). A group
  with only a list or only an item names it `GetAsync` (`Blocks`, `Announcements`, `Instance`). A yes-or-no answer is `Is…Async` or `Are…Async`.
  Request records are `…Parameters`; `…Options` configure the library itself.
- **Requests that differ between servers** (the quote field, the reaction paths, Sharkey's
  single-notification path, endorsements, multiplexed streaming) ask
  `MastodonClient.GetServerAsync`, which detects the server once when
  `MastodonClientOptions.Server` was not given. Where Mastodon's own request is a sensible
  default, a failed detection falls back to it instead of failing the call; only a feature with
  no Mastodon form (emoji reactions) fails.
- Library code awaits with `ConfigureAwait(false)` (Roslynator `RCS1090`, an error under
  `TreatWarningsAsErrors`).
- All JSON goes through a source-generated context: the public models through
  `MastodonJsonContext`, and internal wire types that never reach a caller (a request body
  `…Body`, an error body, a wrapper the client unwraps) through the internal
  `InternalJsonContext`, because the public context's generated properties are public (CS0053).
  Its options must stay the same. Reflection-based `JsonSerializer` calls break trimming and are
  not allowed.
- API calls go through the internal `MastodonHttp` (`MastodonClient.Http`), which adds the
  token per request, applies the timeout, reads the rate-limit and `Link` headers, and maps
  every failure to its exception. Query names are C# names that `QueryBuilder` turns into
  snake_case (`nameof(Paging.MaxId)` becomes `max_id`).
- No UI and no user-facing text: exception and log messages are plain English for developers.
- Secrets (an access token, a client secret, a PKCE verifier, an authorization code) never
  appear in a log message, an exception message or a `ToString()`.
- Every public member has an XML doc comment and an entry in `PublicAPI.Unshipped.txt`; the
  build fails on one without either (`CS1591`, `RS0016`). A member gated by a server version or
  by another server names its `ServerFeature` in its doc comment.
- `TreatWarningsAsErrors` is on for every build of every project, locally too. Do not suppress
  a warning without a comment saying why.
- Every endpoint and entity a change adds is ticked in `docs/coverage.md`, with the task that
  added it.
- **Notifications: both APIs are covered.** Grouped notifications
  (`MastodonClient.GroupedNotifications`, `/api/v2/notifications`) exist only on Mastodon 4.3
  and later and Pleroma 2.11 and later (`ServerFeature.GroupedNotifications`); GoToSocial,
  Akkoma, older Pleroma and the others have only the plain list (`MastodonClient.Notifications`).
  A client on those servers reads its notifications view grouped, and the plain list where it
  wants single notifications (a mentions view, `Types = [NotificationType.Mention]`); on other
  servers it uses the plain list throughout. Streaming delivers plain notifications on every server.
- Every change visible to a caller gets its line in `CHANGELOG.md` under `[Unreleased]`.

## Versioning

GitVersion (`GitVersion.MsBuild`, `GitVersion.yml` in ManualDeployment mode) derives the version
from `v*` tags; no project sets a `<Version>`. The first release is 1.0.0, with no previews
before it. Pushing a `v*` tag runs `.github/workflows/release.yml`, which publishes to nuget.org
through Trusted Publishing. The tag is the point of no return: nuget.org versions are immutable.

Releasing, in order:

1. On a branch: move every line of `PublicAPI.Unshipped.txt` into `PublicAPI.Shipped.txt`, move
   `CHANGELOG.md`'s `[Unreleased]` to `## [x.y.z] - <date>` (the release notes come from that
   section, through `scripts/Get-ChangelogSection.ps1`), and merge to `master` with CI green.
2. Once, before the first release: the `nuget` environment restricted to `v*` tags, the
   `NUGET_USER` secret, and the Trusted Publishing policy on nuget.org, as the block at the top
   of `release.yml` says.
3. Tag the merged commit by name, so the tag cannot land on a branch:
   `git fetch origin`, `git tag -a vX.Y.Z origin/master -m "Version X.Y.Z"`,
   `git push origin vX.Y.Z`.
4. Check the package on nuget.org and the GitHub release's notes.

Since 1.0.0, breaking changes come only in a major version. `EnablePackageValidation` is on, so
every pack compares the package with `PackageValidationBaselineVersion` (1.0.0) from nuget.org
and fails on a removed or changed public type or member; after a breaking major ships, raise the
baseline to it, as the csproj's comment says.

## Tests

- Unit tests run against JSON fixtures through a fake `HttpMessageHandler` and a fake WebSocket
  transport. Every method has a request test (method, path, query, body), and every method that
  returns an entity has a parsing test over a fixture.
- Fixtures are written by hand from the shapes the API documentation describes, with invented
  content (`example.com` and `example.org` accounts, `alice`, `bob`): never copied from the
  documentation, never recorded from real people's posts. A fixture for one server's quirk goes
  under that server's folder in `Fixtures/`.
- Every example in `README.md`'s *Usage* is copied by hand into `ReadmeExampleTests`, which runs
  it against `FakeHttpHandler` and asserts the values the README shows. A change to an example
  changes its test, and the other way round.
- The live suite (`Live/`, trait `Category=Live`) runs against GoToSocial and Mastodon 5.0 in
  Docker, through the library's own sign-in, and skips where `MASTOSHARP_LIVE_SERVER` is not set.
  `pwsh scripts/Start-LiveServers.ps1` starts the servers of `docker-compose.test.yml` (Mastodon
  behind Caddy with an internal certificate) and writes `.env.live`;
  `pwsh scripts/Run-LiveTests.ps1` runs the suite against each; `pwsh scripts/Stop-LiveServers.ps1`
  removes them. Tests that change anything also need `MASTOSHARP_LIVE_WRITE=1`, and admin tests
  `MASTOSHARP_LIVE_ADMIN=1`, which are never set against an account with real followers. CI's
  `live` job runs the same scripts on Ubuntu. `TESTING.md` has the details. A field or shape the
  live suite finds that no fixture has gets a fixture.
