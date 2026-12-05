namespace Oire.MastoSharp.Admin;

/// <summary>
/// One of the checks the server runs on its own setup, as its dashboard shows them
/// (<see cref="AdminServerChecksApi.GetAsync"/>). Mastodon 5.0
/// (<see cref="Servers.ServerFeature.AdminServerChecks"/>).
/// </summary>
/// <remarks>
/// <see cref="Title"/> and <see cref="Explanation"/> are written by the server, in the user's
/// language; <see cref="Explanation"/> is HTML as the server sent it: untrusted, for the caller to
/// sanitize.
/// </remarks>
public sealed record AdminServerCheck {
    /// <summary>Gets which check this is.</summary>
    public AdminServerCheckKey Key { get; init; }

    /// <summary>Gets where the check stands.</summary>
    public AdminServerCheckStatus Status { get; init; }

    /// <summary>Gets whether an administrator ignores the check.</summary>
    public bool Ignored { get; init; }

    /// <summary>Gets how much what the check found matters.</summary>
    public AdminServerCheckSeverity Severity { get; init; }

    /// <summary>Gets how the dashboard sorts the check.</summary>
    public AdminServerCheckCategory Category { get; init; }

    /// <summary>
    /// Gets when the check last ran, or <see langword="null"/> when it has not.
    /// </summary>
    public DateTimeOffset? CheckedAt { get; init; }

    /// <summary>Gets the check's title for people, for its current status.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets what the check found and what to do about it, as HTML, or its error message, or
    /// <see langword="null"/> when there is nothing to explain.
    /// </summary>
    public string? Explanation { get; init; }

    /// <summary>
    /// Gets the address of the page or the documentation that helps fix what the check found, or
    /// <see langword="null"/> when there is none.
    /// </summary>
    public string? SetupUrl { get; init; }
}
