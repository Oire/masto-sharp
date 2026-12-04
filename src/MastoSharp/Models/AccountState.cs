namespace Oire.MastoSharp.Models;

/// <summary>
/// Whether the signed-in user's account can use the API, and if not, why. Mastodon 5.0
/// (<see cref="Servers.ServerFeature.AccountState"/>), on <see cref="CredentialAccount.State"/>. A
/// sign-up through OAuth ends with a token even when the account still waits for its e-mail
/// confirmation or for approval; this says which.
/// </summary>
public sealed record AccountState {
    /// <summary>Gets whether the account is fully usable.</summary>
    public bool Functional { get; init; }

    /// <summary>Gets whether the user has confirmed their e-mail address.</summary>
    public bool Confirmed { get; init; }

    /// <summary>Gets whether the server's moderators have approved the account.</summary>
    public bool Approved { get; init; }

    /// <summary>
    /// Gets the server's own sentence saying why the account is not usable, in the language of the
    /// request, ready to show the user; or <see langword="null"/> when it is usable.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// Gets why the account is not usable, as a code; its <see cref="AccountStateErrorCode.Value"/>
    /// is <see langword="null"/> when it is usable.
    /// </summary>
    public AccountStateErrorCode ErrorCode { get; init; }
}
