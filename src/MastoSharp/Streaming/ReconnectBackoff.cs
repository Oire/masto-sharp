namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The waits between reconnect attempts: 1 second, doubling with each failure up to a maximum,
/// each with 20% jitter either way (never above the maximum), and back to 1 second after
/// <see cref="Reset"/>. Not thread-safe: each socket has its own.
/// </summary>
internal sealed class ReconnectBackoff {
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(1);
    private const double Jitter = 0.2;

    private readonly TimeSpan maxDelay;
    private readonly Random random;
    private int attempt;

    public ReconnectBackoff(TimeSpan maxDelay, Random random) {
        this.maxDelay = maxDelay;
        this.random = random;
    }

    /// <summary>Gets how long a socket must stay open before the waits start again from 1 second.</summary>
    public static TimeSpan ResetAfter { get; } = TimeSpan.FromSeconds(60);

    /// <summary>Gets the next wait, and doubles the one after it.</summary>
    public TimeSpan Next() {
        var baseSeconds = Math.Min(
            InitialDelay.TotalSeconds * Math.Pow(2, attempt), maxDelay.TotalSeconds);

        if (baseSeconds < maxDelay.TotalSeconds) {
            attempt++;
        }

        double sample;

        // A seeded Random a test passes is shared by every socket of a connection; Random.Shared is
        // thread-safe already, and the lock costs nothing next to a reconnect.
        lock (random) {
            sample = random.NextDouble();
        }

        var jittered = baseSeconds * (1 + ((sample * 2) - 1) * Jitter);

        return TimeSpan.FromSeconds(Math.Min(jittered, maxDelay.TotalSeconds));
    }

    /// <summary>Starts the waits again from 1 second.</summary>
    public void Reset() => attempt = 0;
}
