namespace Oire.MastoSharp.Models;

/// <summary>One option of a poll at one revision of its status (<see cref="StatusEditPoll.Options"/>).</summary>
public sealed record StatusEditPollOption {
    /// <summary>Gets the option's text.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;
}
