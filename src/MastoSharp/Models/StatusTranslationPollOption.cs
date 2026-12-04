namespace Oire.MastoSharp.Models;

/// <summary>One translated option of a poll (<see cref="StatusTranslationPoll.Options"/>).</summary>
public sealed record StatusTranslationPollOption {
    /// <summary>Gets the option's translated text.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;
}
