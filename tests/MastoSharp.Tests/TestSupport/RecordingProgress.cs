namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// An <see cref="IProgress{T}"/> that records every report at once, on the thread that makes it,
/// unlike <see cref="Progress{T}"/>, which posts each one to a synchronization context.
/// </summary>
public sealed class RecordingProgress: IProgress<long> {
    private readonly Lock gate = new();
    private readonly List<long> reports = [];

    /// <summary>Gets the values reported so far, in order.</summary>
    public IReadOnlyList<long> Reports {
        get {
            lock (gate) {
                return [.. reports];
            }
        }
    }

    public void Report(long value) {
        lock (gate) {
            reports.Add(value);
        }
    }
}
