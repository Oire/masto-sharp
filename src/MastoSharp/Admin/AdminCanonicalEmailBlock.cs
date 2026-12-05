namespace Oire.MastoSharp.Admin;

/// <summary>
/// An e-mail address no one may sign up with, kept as the hash of its canonical form, so that the
/// server does not keep the address (<see cref="AdminCanonicalEmailBlocksApi"/>). Mastodon 4.0.
/// </summary>
/// <remarks>
/// The canonical form leaves out what does not change where mail goes, such as dots and a
/// <c>+tag</c> in the part before <c>@</c>, so that one block covers every spelling of the address.
/// </remarks>
public sealed record AdminCanonicalEmailBlock {
    /// <summary>Gets the block's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the SHA-256 hash of the canonical address, in hexadecimal.</summary>
    public string CanonicalEmailHash { get; init => field = value ?? string.Empty; } = string.Empty;
}
