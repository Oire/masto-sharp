namespace Oire.MastoSharp.Models;

/// <summary>Who to contact about a server (<see cref="Instance.Contact"/>).</summary>
public sealed record InstanceContact {
    /// <summary>Gets the e-mail address to write to, or an empty string when there is none.</summary>
    public string Email { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the account to write to, or <see langword="null"/> when there is none.</summary>
    public Account? Account { get; init; }
}
