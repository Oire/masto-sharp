namespace Oire.MastoSharp.Auth;

/// <summary>What to register an app with, for <see cref="MastodonAuthorization.RegisterAppAsync"/>.</summary>
public sealed record AppRegistrationParameters {
    /// <summary>Gets the app's name, which the authorization page and the user's posts show.</summary>
    public required string ClientName { get; init; }

    /// <summary>
    /// Gets where the server may send the user after authorization: a
    /// <see cref="LoopbackRedirectListener.RedirectUri"/>, an app's own address, or
    /// <see cref="AuthorizationRequest.OutOfBandRedirectUri"/> to have the server show the code
    /// for the user to paste. An app that offers both ways registers both. At least one.
    /// </summary>
    public required IReadOnlyList<Uri> RedirectUris { get; init; }

    /// <summary>
    /// Gets the scopes the app may ask for; each authorization asks for these or fewer. The
    /// default is <see cref="OAuthScopes.Read"/> alone, as the server's own default.
    /// </summary>
    public OAuthScopes Scopes { get; init; } = new(OAuthScopes.Read);

    /// <summary>Gets the address of the app's website, or <see langword="null"/> (the default) for none.</summary>
    public string? Website { get; init; }
}
