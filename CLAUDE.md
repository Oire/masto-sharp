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

The plan it is built from is [docs/plans/001-mastosharp-library.md](docs/plans/001-mastosharp-library.md),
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

## Solution layout

The solution file is **`Oire.MastoSharp.slnx`** (XML format), not a `.sln`.

- `src/MastoSharp`: the library, the only shipped package (`Oire.MastoSharp`).
- `tests/MastoSharp.Tests`: xUnit and AwesomeAssertions, with `SourceLayoutTests`.
- `samples/MastoSharp.Samples.Cli`: a console sample, and the trimming and NativeAOT smoke test.
  Its namespace is `Samples.Cli`, not `Samples.Console`, which would hide `System.Console`.
- `docs/coverage.md`: the coverage checklist. `docs/plans/`: the implementation plans.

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
  `{ get; init => field = value ?? []; } = [];` (or `?? string.Empty`, `?? new()`). Open enums
  are `readonly record struct` types over a `string? Value`, with `OpenEnumConverter<T>` and an
  explicit `IOpenEnum<T>.FromValue`. Times are `DateTimeOffset`, read by the context-wide
  `FlexibleDateConverter`.
- Every call is async and takes a `CancellationToken`, last.
- Library code awaits with `ConfigureAwait(false)` (Roslynator `RCS1090`, an error under
  `TreatWarningsAsErrors`).
- All JSON goes through `MastodonJsonContext`. Reflection-based `JsonSerializer` calls break
  trimming and are not allowed. Internal wire types that never reach a caller (an error body, a
  wrapper the client unwraps) go in the internal `InternalJsonContext` instead, because the
  public context's generated properties are public. Its options must stay the same.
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
- The live suite runs against GoToSocial and Mastodon in Docker, and skips where
  `MASTOSHARP_LIVE_SERVER` is not set.
