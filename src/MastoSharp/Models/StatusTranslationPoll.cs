namespace Oire.MastoSharp.Models;

/// <summary>A status's poll, translated (<see cref="StatusTranslation.Poll"/>). Mastodon 4.2.</summary>
public sealed record StatusTranslationPoll {
    /// <summary>Gets the poll's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the translated options, in the poll's order.</summary>
    public IReadOnlyList<StatusTranslationPollOption> Options { get; init => field = value ?? []; } = [];
}
