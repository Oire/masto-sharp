namespace Oire.MastoSharp.Models;

/// <summary>The poll of a status at one revision (<see cref="StatusEdit.Poll"/>): its options alone.</summary>
public sealed record StatusEditPoll {
    /// <summary>Gets the poll's options at this revision, in order.</summary>
    public IReadOnlyList<StatusEditPollOption> Options { get; init => field = value ?? []; } = [];
}
