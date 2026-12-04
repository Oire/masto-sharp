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

[Unreleased]: https://github.com/Oire/masto-sharp/commits/master
