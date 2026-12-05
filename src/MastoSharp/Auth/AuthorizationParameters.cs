namespace Oire.MastoSharp.Auth;

/// <summary>
/// The optional parts of an authorization request, for
/// <see cref="MastodonAuthorization.CreateAuthorizationRequest"/>.
/// </summary>
public sealed record AuthorizationParameters {
    /// <summary>
    /// Gets whether the server asks the user to sign in again even when they are signed in
    /// (<c>force_login</c>), so that a second account on the same server can be added. Every
    /// server knows it. The default is <see langword="false"/>.
    /// </summary>
    public bool ForceLogin { get; init; }

    /// <summary>
    /// Gets what the authorization page shows first, or <see langword="null"/> (the default) for
    /// the server's own choice: <see cref="OAuthPrompt.Create"/> sends the user to the sign-up
    /// form instead of the sign-in form. Mastodon 5.0 (<see cref="Servers.ServerFeature.OAuthSignUp"/>);
    /// a server that does not know it shows its sign-in form.
    /// </summary>
    /// <remarks>
    /// A sign-up through OAuth ends like a sign-in, with a code to exchange. The new account may
    /// still wait for its e-mail confirmation or for approval, which
    /// <see cref="Models.CredentialAccount.State"/> tells.
    /// </remarks>
    public OAuthPrompt? Prompt { get; init; }

    /// <summary>
    /// Gets the invite code to sign up with, used with <see cref="OAuthPrompt.Create"/>: the last
    /// segment of an invite link (<c>https://example.com/invite/&lt;code&gt;</c>). The default is
    /// <see langword="null"/>. Mastodon 5.0 (<see cref="Servers.ServerFeature.OAuthSignUp"/>).
    /// </summary>
    public string? InviteCode { get; init; }

    /// <summary>
    /// Gets the language of the authorization page, as an ISO 639-1 code such as <c>fr</c>
    /// (<c>lang</c>), or <see langword="null"/> (the default) for the server's choice.
    /// </summary>
    public string? Language { get; init; }
}
