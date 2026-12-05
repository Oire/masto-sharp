namespace Oire.MastoSharp.Models;

/// <summary>
/// An account the user mutes, as <see cref="Api.MutesApi.GetAsync"/> lists it: everything an
/// <see cref="Account"/> has, and when the mute ends.
/// </summary>
public sealed record MutedAccount: Account {
    /// <summary>
    /// Gets when the mute ends, or <see langword="null"/> for a mute that does not end, and on
    /// servers that do not say (before Mastodon 3.3, <see cref="Servers.ServerFeature.MuteDuration"/>).
    /// </summary>
    public DateTimeOffset? MuteExpiresAt { get; init; }
}
