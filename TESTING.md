# Testing MastoSharp

MastoSharp has two kinds of tests, in one project (`tests/MastoSharp.Tests`):

- **Unit tests**, the great majority. They need no server: requests go through a fake
  `HttpMessageHandler` and are answered with hand-written JSON fixtures (`Fixtures/<server>/`),
  streaming goes through the public `InMemoryStreamingTransport` or a WebSocket server on
  `127.0.0.1`, and time is a fake `TimeProvider`.
- **The live suite** (`Live/`), which signs in to real servers and calls them. Every live test
  carries the trait `Category=Live` and skips unless `MASTOSHARP_LIVE_SERVER` is set, so a plain
  `dotnet test` runs the unit tests and reports the live tests as skipped.

## Unit tests

```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

These, with the format check, the Release build, the pack rehearsal and the NativeAOT publish of
the sample, are the validation commands in `CLAUDE.md`, and CI runs them on Linux, Windows and
macOS.

## The live suite in Docker

Two throwaway servers run in Docker from `docker-compose.test.yml`:

- **GoToSocial** on <http://localhost:8080>, over plain HTTP, which GoToSocial allows for
  testing, with SQLite. It still gives its streaming address as `wss://localhost:8080`, which the
  library streams from over `ws://`.
- **Mastodon** on <https://localhost>: its web, streaming and Sidekiq processes over PostgreSQL and
  Redis, behind **Caddy**, because Mastodon in production mode accepts only HTTPS. Caddy answers
  with a certificate from its own internal authority, whose root certificate the start script
  copies out; the suite trusts that one root for that server, and nothing else.

Ports 443 and 8080 must be free on the machine. The start script checks them and stops if
something holds either.

### Windows: Docker Desktop

On Windows the servers run in Docker Desktop, whose engine runs in its own WSL 2 distribution, so
WSL 2 must be installed and running underneath it. Nothing is typed inside WSL: every command
below is typed on Windows, in PowerShell or Git Bash, and Docker Desktop forwards each published
port to Windows' `localhost`. The scripts are PowerShell 7 (`pwsh`), which also runs them on
Linux, where CI uses the same scripts.

### The three scripts

```bash
pwsh scripts/Start-LiveServers.ps1
pwsh scripts/Run-LiveTests.ps1
pwsh scripts/Stop-LiveServers.ps1
```

- `Start-LiveServers.ps1` stops any earlier run and removes its volumes; writes `.env.live`
  (ignored by git) with secrets generated for this run, most of them by the Mastodon image itself;
  starts the services and waits for each health check, naming the one that does not come up in
  time; sets up Mastodon's database; creates the accounts `alice` (the owner, an admin) and `bob`
  on Mastodon with `tootctl`, and the same accounts, with the same passwords, on GoToSocial with
  its `admin account` commands; copies Caddy's root certificate to `.live/caddy-root.crt`; and
  appends to `.env.live`, and prints, the variables the suite reads. With the images already
  pulled it takes about a minute; the first pull of the images takes longer.
- `Run-LiveTests.ps1` loads `.env.live` and runs `dotnet test --filter Category=Live` once per
  server, with `MASTOSHARP_LIVE_WRITE=1` and `MASTOSHARP_LIVE_ADMIN=1`, since both servers are
  throwaway. `-Server GoToSocial` or `-Server Mastodon` runs one of them only.
- `Stop-LiveServers.ps1` stops the servers and removes their volumes, `.env.live` and the copied
  certificate. Nothing of a run survives it.

Every `docker compose` call in the scripts and in CI passes
`-f docker-compose.test.yml --env-file .env.live`, since compose reads only `.env` on its own. To
read a service's logs while the servers run:

```bash
docker compose -f docker-compose.test.yml --env-file .env.live logs mastodon-web
```

Mastodon limits deleting posts to 30 in 30 minutes per account, and each run deletes what it
posts, so after two or three runs against the same servers within half an hour, the next one
fails with 429 (Too many requests). Start the servers afresh to run again at once.

### What the suite does

- **Sign-in** (`LiveSignIn`) goes through the library's own sign-in, end to end: it registers an
  app with the out-of-band redirect, opens the authorization URL in a cookie-keeping `HttpClient`,
  posts the server's sign-in form (with its CSRF field where it has one) with the account's e-mail
  and password, posts the authorization form, takes the code from the out-of-band page, and
  exchanges it with `ExchangeCodeAsync`. `alice` asks for `read write follow push`, plus
  `admin:read admin:write` where admin tests run; `bob` for the first four. A failure names the
  form step it failed at.
- **Read tests**: detection and the API base URI it reports, the instance, verify credentials,
  each timeline's first page and its next page, a thread, notifications (grouped where the server
  groups them), markers, lists, filters, search, trends, collections and announcements.
- **Write tests**, as `alice` with `bob` as the other party: a post edited and deleted, a reply
  with a content warning, a Markdown post where the server lists Markdown, a poll, a media upload
  with a description, favorite, bookmark and boost and undoing each, a quote of `bob`'s post where
  quotes can be posted, a list with a member, a filter, a collection with `bob` (Mastodon), and
  following `bob`. Each deletes what it made.
- **Admin tests**: the accounts list with `bob` in it, a domain block, dimensions over the last
  week, and Mastodon's server checks.
- **Streaming**: `alice` streams her user stream with `MultiplexMode.Auto`, `bob` mentions her,
  and the notification must arrive within 30 seconds.

A test for a feature the server does not support (`ServerFeatures` answers `Unsupported`) skips
and says so; an `Unknown` answer runs it.

Where the two servers differ, the suite allows for it:

- GoToSocial's default post visibility is unlisted, where Mastodon's is public, and GoToSocial
  answers 404 for the timeline of a hashtag no post on it has carried. Where writing is allowed,
  the timeline test first posts three public posts with a tag made for that run, whose timeline
  then holds only them: its first page of two and the page `Next` links to must hold the three.
  The home, public and local timelines depend on the tests before it and on when the server fills
  its feeds in the background, so the test only reads two pages of each. Without writing, a 404
  for the shared tag counts as an empty timeline.
- GoToSocial answers 410 (Gone) for a post that was deleted, where Mastodon answers 404; both are
  a `MastodonNotFoundException`.
- Mastodon 5.0 features a local account in a collection only when the account is discoverable, so
  the collection test makes `bob` discoverable and then puts his setting back.

## The variables

- `MASTOSHARP_LIVE_SERVER`: the server to test, its address, such as `https://localhost`.
  Without it, the live suite skips.
- `MASTOSHARP_LIVE_TOKEN`: an access token for the main account, in place of signing in.
- `MASTOSHARP_LIVE_ALICE_EMAIL` and `MASTOSHARP_LIVE_ALICE_PASSWORD`: the main account's sign-in,
  for `LiveSignIn`.
- `MASTOSHARP_LIVE_BOB_EMAIL` and `MASTOSHARP_LIVE_BOB_PASSWORD`: the other party's sign-in.
  Without `bob`, the tests that need him skip.
- `MASTOSHARP_LIVE_ALICE_TOKEN` and `MASTOSHARP_LIVE_BOB_TOKEN`: tokens for either account, in
  place of its e-mail and password.
- `MASTOSHARP_LIVE_CA`: a root certificate to trust besides the system's: Caddy's, for the Docker
  Mastodon.
- `MASTOSHARP_LIVE_WRITE`: `1` to run the tests that post, follow or change anything.
- `MASTOSHARP_LIVE_ADMIN`: `1` to run the admin tests.
- `MASTOSHARP_LIVE_GOTOSOCIAL` and `MASTOSHARP_LIVE_MASTODON`: the two Docker servers' addresses,
  which `Run-LiveTests.ps1` puts in `MASTOSHARP_LIVE_SERVER` in turn.

## Against a real test account

The read tests also run against a real server, with a token for a test account (from the sample's
`signin`, say), and change nothing there:

```bash
MASTOSHARP_LIVE_SERVER=https://example.social MASTOSHARP_LIVE_TOKEN=<token> dotnet test --filter Category=Live
```

**Never set `MASTOSHARP_LIVE_WRITE` or `MASTOSHARP_LIVE_ADMIN` against an account with real
followers**, or on a server you do not run for testing: the write tests post, follow and boost,
and the admin tests change the server's moderation settings. They are meant for the throwaway
Docker servers only.

## Continuous integration

`.github/workflows/dotnet.yml` runs the unit tests on Ubuntu, Windows and macOS, where the live
suite skips, and has a separate `live` job on Ubuntu: it runs `Start-LiveServers.ps1`, loads
`.env.live` into the job's environment, runs `Run-LiveTests.ps1`, prints every service's logs when
a step fails, and runs `Stop-LiveServers.ps1` whatever happened.
