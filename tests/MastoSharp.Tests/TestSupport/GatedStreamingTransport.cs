using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// An <see cref="InMemoryStreamingTransport"/> whose sends a test can hold (<see cref="HoldSends"/>)
/// or make fail (<see cref="FailNextSend"/>), to reach the moments a connection is sending.
/// </summary>
public sealed class GatedStreamingTransport: IStreamingTransport {
    private readonly Lock gate = new();
    private readonly Queue<Exception> failures = new();
    private TaskCompletionSource? held;
    private TaskCompletionSource waiting = NewSignal();

    public InMemoryStreamingTransport Inner { get; } = new();

    /// <summary>Gets a task that completes once a send is waiting on <see cref="HoldSends"/>.</summary>
    public Task SendWaiting {
        get {
            lock (gate) {
                return waiting.Task;
            }
        }
    }

    /// <summary>Makes every send wait until <see cref="ReleaseSends"/>.</summary>
    public void HoldSends() {
        lock (gate) {
            held ??= NewSignal();
            waiting = NewSignal();
        }
    }

    public void ReleaseSends() {
        TaskCompletionSource? release;

        lock (gate) {
            release = held;
            held = null;
        }

        release?.TrySetResult();
    }

    /// <summary>Makes the next send fail with <paramref name="exception"/>, sending nothing.</summary>
    public void FailNextSend(Exception exception) {
        lock (gate) {
            failures.Enqueue(exception);
        }
    }

    public async Task<IStreamingSession> ConnectAsync(
        Uri url, IReadOnlyList<string> subprotocols, CancellationToken cancellationToken) =>
        new GatedStreamingSession(this, await Inner.ConnectAsync(url, subprotocols, cancellationToken));

    internal async Task BeforeSendAsync(CancellationToken cancellationToken) {
        TaskCompletionSource? release;

        lock (gate) {
            release = held;
            waiting.TrySetResult();
        }

        if (release is not null) {
            await release.Task.WaitAsync(cancellationToken);
        }

        lock (gate) {
            if (failures.TryDequeue(out var failure)) {
                throw failure;
            }
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
