namespace Oire.MastoSharp.Streaming;

/// <summary>
/// Whether a <see cref="StreamingConnection"/> carries every subscription on one socket or opens one
/// socket per stream (<see cref="StreamingOptions.Multiplex"/>).
/// </summary>
public enum MultiplexMode {
    /// <summary>
    /// Decide from the server (the default): one socket per stream where
    /// <see cref="Servers.ServerFeatures"/> answers <see cref="Servers.ServerFeature.StreamingMultiplex"/>
    /// as unsupported (Mastodon before 3.3), otherwise one socket for every subscription.
    /// </summary>
    Auto,

    /// <summary>
    /// One socket for every subscription, which subscribes and unsubscribes with
    /// <c>{"type":"subscribe","stream":…}</c> messages. Mastodon 3.3
    /// (<see cref="Servers.ServerFeature.StreamingMultiplex"/>).
    /// </summary>
    Multiplexed,

    /// <summary>One socket per subscription, naming its stream in the address (<c>?stream=…</c>).</summary>
    PerStream,
}
