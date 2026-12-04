using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// A logger that writes each line, with its exception, into <see cref="CapturingLoggerProvider"/>'s list.
/// </summary>
public sealed class CapturingLogger(string category, ConcurrentQueue<string> lines): ILogger {
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        lines.Enqueue($"{category} {logLevel}: {formatter(state, exception)} {exception}");
}
