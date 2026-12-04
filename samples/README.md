# MastoSharp samples

## MastoSharp.Samples.Cli

A console demonstration of the library: it detects a server, signs in, reads the home timeline
and a thread, and streams the user's events.

```bash
dotnet run --project samples/MastoSharp.Samples.Cli -- detect <address>
dotnet run --project samples/MastoSharp.Samples.Cli -- signin <address>
dotnet run --project samples/MastoSharp.Samples.Cli -- signin <address> --oob
dotnet run --project samples/MastoSharp.Samples.Cli -- home <address> <token>
dotnet run --project samples/MastoSharp.Samples.Cli -- thread <address> <token> <status id>
dotnet run --project samples/MastoSharp.Samples.Cli -- stream <address> <token>
dotnet run --project samples/MastoSharp.Samples.Cli -- --self-test
```

The address is what a user would type: a domain (`mastodon.social`), a URL, or a handle
(`@alice@example.com`).

- `detect` prints what the server detection found: the software and its version, Mastodon's API
  version, the API base URI (which may differ from the handle's domain), the account domain, the
  post formats the server accepts, and whether it supports a few features.
- `signin` registers an app with the `read` scope, prints the authorization address and opens it
  in the default browser, waits for the browser to come back to a loopback listener on
  `127.0.0.1`, and prints the access token once. Keep the token secret: anyone who has it can
  read your account. With `--oob`, the server shows a code instead, which you paste back (the
  code alone, or the whole address the browser ended on).
- `home` prints the newest 20 posts of the home timeline: the author, the time, and the text with
  its HTML tags stripped crudely, which is good enough to read and nothing more.
- `thread` prints a post, the posts it replies to, and the replies to it.
- `stream` prints the user stream's posts, notifications, deletions and edits until Ctrl+C,
  including when the connection drops and when it is back, and after a reconnect the posts it
  missed meanwhile.
- `--self-test` parses a few embedded JSON documents and a streaming message, with no server, and
  exits with 0 when they read correctly.

Its output is plain lines, with no color and no progress animation, so it reads well with a
screen reader such as JAWS or NVDA.

It doubles as the trimming and NativeAOT smoke test that CI runs on every push, so it must stay
free of reflection:

```bash
dotnet publish samples/MastoSharp.Samples.Cli -c Release -p:PublishTrimmed=true
dotnet publish samples/MastoSharp.Samples.Cli -c Release -p:PublishAot=true
```

Both must complete with no trim warnings, and CI then runs the AOT build with `--self-test`. If a
change introduces a warning, the fix belongs in the library, usually a reflection-based
`JsonSerializer` call that should go through `MastodonJsonContext` instead. NativeAOT needs the
platform's native toolchain: on Windows, the Visual Studio "Desktop development with C++"
workload; on Linux, `clang` and `zlib1g-dev`; on macOS, the Xcode command line tools.
