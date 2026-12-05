namespace Oire.MastoSharp.Models;

/// <summary>One of a poll's answers.</summary>
public sealed record PollOption {
    /// <summary>Gets the answer's text.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets how many votes the answer received, or <see langword="null"/> when the results are
    /// not published yet.
    /// </summary>
    public int? VotesCount { get; init; }
}
