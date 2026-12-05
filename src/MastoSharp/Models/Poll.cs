namespace Oire.MastoSharp.Models;

/// <summary>A poll attached to a status. Mastodon 2.8 (<see cref="Servers.ServerFeature.Polls"/>).</summary>
public sealed record Poll {
    /// <summary>Gets the poll's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the poll ends, or <see langword="null"/> when it does not.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Gets whether the poll has ended.</summary>
    public bool Expired { get; init; }

    /// <summary>Gets whether a voter may choose more than one answer.</summary>
    public bool Multiple { get; init; }

    /// <summary>Gets how many votes the poll received.</summary>
    public int VotesCount { get; init; }

    /// <summary>
    /// Gets how many accounts voted, which differs from <see cref="VotesCount"/> when
    /// <see cref="Multiple"/> is true, or <see langword="null"/> when the poll allows one answer.
    /// </summary>
    public int? VotersCount { get; init; }

    /// <summary>Gets the answers.</summary>
    public IReadOnlyList<PollOption> Options { get; init => field = value ?? []; } = [];

    /// <summary>Gets the custom emoji used in the answers. Empty when there are none.</summary>
    public IReadOnlyList<CustomEmoji> Emojis { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether the user voted, or <see langword="null"/> when there is no signed-in user.
    /// </summary>
    public bool? Voted { get; init; }

    /// <summary>
    /// Gets the indexes in <see cref="Options"/> of the answers the user chose. Empty when the
    /// user has not voted or there is no signed-in user.
    /// </summary>
    public IReadOnlyList<int> OwnVotes { get; init => field = value ?? []; } = [];
}
