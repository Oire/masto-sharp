namespace Oire.MastoSharp.Api;

/// <summary>
/// A poll to post with a status (<see cref="PostStatusParameters.Poll"/>). Mastodon 2.8
/// (<see cref="Servers.ServerFeature.Polls"/>). A poll and media exclude each other.
/// </summary>
public sealed record PollParameters {
    /// <summary>
    /// Gets the options to vote on, in order (<c>poll[options][]</c>). The instance document's
    /// <see cref="Models.InstancePollsConfiguration"/> says how many a server takes, and how long
    /// each may be.
    /// </summary>
    public IReadOnlyList<string> Options { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets how long the poll stays open (<c>poll[expires_in]</c>), sent in whole seconds. The
    /// instance document's <see cref="Models.InstancePollsConfiguration"/> gives the shortest and
    /// longest a server takes.
    /// </summary>
    public TimeSpan ExpiresIn { get; init; }

    /// <summary>
    /// Gets whether voters may choose more than one option (<c>poll[multiple]</c>). False by
    /// default.
    /// </summary>
    public bool Multiple { get; init; }

    /// <summary>
    /// Gets whether the vote counts stay hidden until the poll ends (<c>poll[hide_totals]</c>).
    /// False by default.
    /// </summary>
    public bool HideTotals { get; init; }

    internal PostStatusPollBody ToBody() => new() {
        Options = Options,
        ExpiresIn = (long)ExpiresIn.TotalSeconds,
        Multiple = Multiple ? true : null,
        HideTotals = HideTotals ? true : null,
    };
}
