using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Keeps every log line, at every level, with its exception, so a test can assert that a secret
/// never reaches a log. It is its own logger factory, so tests need no logging package beyond the
/// abstractions.
/// </summary>
public sealed class CapturingLoggerProvider: ILoggerProvider, ILoggerFactory {
    private readonly ConcurrentQueue<string> lines = new();

    /// <summary>Gets every line logged so far: the category, the level, the message and any exception.</summary>
    public IReadOnlyList<string> Lines => [.. lines];

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, lines);

    public void AddProvider(ILoggerProvider provider) { }

    public void Dispose() { }
}
