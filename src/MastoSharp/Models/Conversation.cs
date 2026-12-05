namespace Oire.MastoSharp.Models;

/// <summary>
/// A conversation of private mentions (direct messages): the accounts in it besides the user, and
/// its latest status.
/// </summary>
public sealed record Conversation {
    /// <summary>Gets the conversation's ID: a string, not always a number.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the conversation has a status the user has not read.</summary>
    public bool Unread { get; init; }

    /// <summary>
    /// Gets the accounts taking part in the conversation, the user left out. Empty when the server
    /// sends none.
    /// </summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the conversation's latest status, or <see langword="null"/> when the server sends none
    /// (the status was deleted, say).
    /// </summary>
    public Status? LastStatus { get; init; }
}
