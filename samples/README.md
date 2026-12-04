# MastoSharp samples

## MastoSharp.Samples.Cli

A console demonstration of the library. For now it prints the library's version and the
`User-Agent` product token it sends to servers; detecting a server, signing in, reading the
home timeline and streaming it come later, as the library grows.

```bash
dotnet run --project samples/MastoSharp.Samples.Cli
```

Its output is plain lines, with no color and no progress animation, so it reads well with a
screen reader such as JAWS or NVDA.

It doubles as the trimming and NativeAOT smoke test that CI runs on every push, so it must stay
free of reflection:

```bash
dotnet publish samples/MastoSharp.Samples.Cli -c Release -p:PublishTrimmed=true
dotnet publish samples/MastoSharp.Samples.Cli -c Release -p:PublishAot=true
```

Both must complete with no trim warnings. If a change introduces one, the fix belongs in the
library, usually a reflection-based `JsonSerializer` call that should go through
`MastodonJsonContext` instead. NativeAOT needs the platform's native toolchain: on Windows, the
Visual Studio "Desktop development with C++" workload; on Linux, `clang` and `zlib1g-dev`; on
macOS, the Xcode command line tools.
